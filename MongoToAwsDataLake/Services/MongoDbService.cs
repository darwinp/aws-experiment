using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoToAwsDataLake.Models;

namespace MongoToAwsDataLake.Services;

public class MongoDbService
{
    private readonly IMongoCollection<BsonDocument> _collection;
    private readonly ILogger<MongoDbService> _logger;
    private readonly MongoDBConfig _config;

    public MongoDbService(MigrationConfig config, ILogger<MongoDbService> logger)
    {
        _logger = logger;
        _config = config.MongoDB;

        try
        {
            var client = new MongoClient(_config.ConnectionString);
            var database = client.GetDatabase(_config.DatabaseName);
            _collection = database.GetCollection<BsonDocument>(_config.CollectionName);

            _logger.LogInformation("Successfully connected to MongoDB: {Database}.{Collection}",
                _config.DatabaseName, _config.CollectionName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to MongoDB");
            throw;
        }
    }

    public async Task<long> GetDocumentCountAsync()
    {
        try
        {
            var count = await _collection.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            _logger.LogInformation("Total documents in collection: {Count}", count);
            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document count");
            throw;
        }
    }

    public async IAsyncEnumerable<List<BsonDocument>> GetDocumentBatchesAsync()
    {
        var cursor = await _collection.FindAsync(FilterDefinition<BsonDocument>.Empty);
        var batchSize = _config.BatchSize;
        var batch = new List<BsonDocument>();
        var processedCount = 0;

        await foreach (var document in cursor.ToAsyncEnumerable())
        {
            batch.Add(document);
            processedCount++;

            if (batch.Count >= batchSize)
            {
                _logger.LogInformation("Yielding batch of {Count} documents (Total processed: {Total})",
                    batch.Count, processedCount);
                yield return new List<BsonDocument>(batch);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            _logger.LogInformation("Yielding final batch of {Count} documents (Total processed: {Total})",
                batch.Count, processedCount);
            yield return batch;
        }
    }

    public async Task<List<BsonDocument>> GetAllDocumentsAsync()
    {
        try
        {
            var documents = await _collection.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync();
            _logger.LogInformation("Retrieved {Count} documents from MongoDB", documents.Count);
            return documents;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving documents from MongoDB");
            throw;
        }
    }
}
