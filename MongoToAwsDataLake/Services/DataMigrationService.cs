using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoToAwsDataLake.Models;
using Newtonsoft.Json;

namespace MongoToAwsDataLake.Services;

public class DataMigrationService
{
    private readonly MongoDbService _mongoDbService;
    private readonly AwsS3Service _awsS3Service;
    private readonly MigrationConfig _config;
    private readonly ILogger<DataMigrationService> _logger;

    public DataMigrationService(
        MongoDbService mongoDbService,
        AwsS3Service awsS3Service,
        MigrationConfig config,
        ILogger<DataMigrationService> logger)
    {
        _mongoDbService = mongoDbService;
        _awsS3Service = awsS3Service;
        _config = config;
        _logger = logger;
    }

    public async Task<MigrationResult> MigrateAsync()
    {
        var result = new MigrationResult
        {
            StartTime = DateTime.UtcNow
        };

        try
        {
            _logger.LogInformation("Starting MongoDB to AWS Data Lake migration");

            // Verify S3 bucket exists
            var bucketExists = await _awsS3Service.BucketExistsAsync();
            if (!bucketExists)
            {
                throw new Exception($"S3 bucket '{_config.AWS.S3BucketName}' does not exist");
            }

            // Get total document count
            result.TotalDocuments = await _mongoDbService.GetDocumentCountAsync();

            if (result.TotalDocuments == 0)
            {
                _logger.LogWarning("No documents found in MongoDB collection");
                result.EndTime = DateTime.UtcNow;
                return result;
            }

            // Process documents in batches
            var batchNumber = 0;
            await foreach (var batch in _mongoDbService.GetDocumentBatchesAsync())
            {
                batchNumber++;
                try
                {
                    await ProcessBatchAsync(batch, batchNumber, result);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing batch {BatchNumber}", batchNumber);
                    result.Errors.Add($"Batch {batchNumber}: {ex.Message}");
                    result.FailedDocuments += batch.Count;
                }
            }

            result.EndTime = DateTime.UtcNow;

            _logger.LogInformation(
                "Migration completed. Total: {Total}, Success: {Success}, Failed: {Failed}, Files: {Files}, Duration: {Duration}",
                result.TotalDocuments,
                result.SuccessfulDocuments,
                result.FailedDocuments,
                result.FilesCreated,
                result.Duration);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error during migration");
            result.EndTime = DateTime.UtcNow;
            result.Errors.Add($"Critical error: {ex.Message}");
            throw;
        }
    }

    private async Task ProcessBatchAsync(List<BsonDocument> batch, int batchNumber, MigrationResult result)
    {
        _logger.LogInformation("Processing batch {BatchNumber} with {Count} documents", batchNumber, batch.Count);

        try
        {
            // Convert BSON documents to JSON
            var jsonDocuments = batch.Select(doc => doc.ToJson(new MongoDB.Bson.IO.JsonWriterSettings
            {
                OutputMode = MongoDB.Bson.IO.JsonOutputMode.RelaxedExtendedJson
            })).ToList();

            // Generate file name
            var fileName = GenerateFileName(batchNumber, batch);

            // Upload to S3
            await _awsS3Service.UploadBatchAsync(
                jsonDocuments,
                fileName,
                _config.Migration.CompressFiles);

            result.SuccessfulDocuments += batch.Count;
            result.FilesCreated++;

            _logger.LogInformation("Successfully uploaded batch {BatchNumber} to S3", batchNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process batch {BatchNumber}", batchNumber);
            throw;
        }
    }

    private string GenerateFileName(int batchNumber, List<BsonDocument> batch)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd-HHmmss");
        var fileName = $"{_config.MongoDB.CollectionName}_batch_{batchNumber:D6}_{timestamp}.json";

        // If partitioning by date, add date prefix
        if (_config.Migration.PartitionByDate && batch.Count > 0)
        {
            try
            {
                var firstDoc = batch[0];
                DateTime? dateValue = null;

                // Try to extract date from the specified field
                if (firstDoc.Contains(_config.Migration.DateField))
                {
                    var field = firstDoc[_config.Migration.DateField];

                    if (field.IsObjectId)
                    {
                        dateValue = field.AsObjectId.CreationTime;
                    }
                    else if (field.IsString && DateTime.TryParse(field.AsString, out var parsedDate))
                    {
                        dateValue = parsedDate;
                    }
                    else if (field.BsonType == BsonType.DateTime)
                    {
                        dateValue = field.ToUniversalTime();
                    }
                }

                if (dateValue.HasValue)
                {
                    var datePrefix = dateValue.Value.ToString("yyyy/MM/dd");
                    fileName = $"{datePrefix}/{fileName}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not partition by date, using default naming");
            }
        }

        return fileName;
    }
}
