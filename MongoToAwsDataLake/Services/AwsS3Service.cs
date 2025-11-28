using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using MongoToAwsDataLake.Models;
using System.IO.Compression;
using System.Text;

namespace MongoToAwsDataLake.Services;

public class AwsS3Service
{
    private readonly IAmazonS3 _s3Client;
    private readonly ILogger<AwsS3Service> _logger;
    private readonly AWSConfig _config;

    public AwsS3Service(IAmazonS3 s3Client, MigrationConfig config, ILogger<AwsS3Service> logger)
    {
        _s3Client = s3Client;
        _logger = logger;
        _config = config.AWS;
    }

    public async Task<bool> BucketExistsAsync()
    {
        try
        {
            var response = await _s3Client.ListBucketsAsync();
            var bucketExists = response.Buckets.Any(b => b.BucketName == _config.S3BucketName);

            if (bucketExists)
            {
                _logger.LogInformation("S3 bucket '{Bucket}' exists", _config.S3BucketName);
            }
            else
            {
                _logger.LogWarning("S3 bucket '{Bucket}' does not exist", _config.S3BucketName);
            }

            return bucketExists;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if S3 bucket exists");
            throw;
        }
    }

    public async Task<string> UploadDataAsync(string data, string fileName, bool compress = false)
    {
        try
        {
            var key = $"{_config.S3KeyPrefix}{fileName}";
            byte[] dataBytes;

            if (compress)
            {
                key += ".gz";
                dataBytes = CompressData(data);
                _logger.LogInformation("Compressed data from {Original} to {Compressed} bytes",
                    Encoding.UTF8.GetByteCount(data), dataBytes.Length);
            }
            else
            {
                dataBytes = Encoding.UTF8.GetBytes(data);
            }

            using var stream = new MemoryStream(dataBytes);
            var putRequest = new PutObjectRequest
            {
                BucketName = _config.S3BucketName,
                Key = key,
                InputStream = stream,
                ContentType = compress ? "application/gzip" : "application/json"
            };

            var response = await _s3Client.PutObjectAsync(putRequest);

            if (response.HttpStatusCode == System.Net.HttpStatusCode.OK)
            {
                _logger.LogInformation("Successfully uploaded file to S3: s3://{Bucket}/{Key}",
                    _config.S3BucketName, key);
                return key;
            }
            else
            {
                throw new Exception($"Failed to upload to S3. Status code: {response.HttpStatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading data to S3");
            throw;
        }
    }

    public async Task<List<string>> UploadBatchAsync(List<string> jsonDocuments, string batchFileName, bool compress = false)
    {
        var uploadedKeys = new List<string>();

        try
        {
            var jsonArray = $"[{string.Join(",", jsonDocuments)}]";
            var key = await UploadDataAsync(jsonArray, batchFileName, compress);
            uploadedKeys.Add(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading batch to S3");
            throw;
        }

        return uploadedKeys;
    }

    private byte[] CompressData(string data)
    {
        var bytes = Encoding.UTF8.GetBytes(data);
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionMode.Compress))
        {
            gzip.Write(bytes, 0, bytes.Length);
        }
        return output.ToArray();
    }
}
