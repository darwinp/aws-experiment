namespace MongoToAwsDataLake.Models;

public class MigrationConfig
{
    public MongoDBConfig MongoDB { get; set; } = new();
    public AWSConfig AWS { get; set; } = new();
    public MigrationOptions Migration { get; set; } = new();
}

public class MongoDBConfig
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string CollectionName { get; set; } = string.Empty;
    public int BatchSize { get; set; } = 1000;
}

public class AWSConfig
{
    public string Region { get; set; } = "us-east-1";
    public string S3BucketName { get; set; } = string.Empty;
    public string S3KeyPrefix { get; set; } = "mongodb-migration/";
    public string? ProfileName { get; set; }
}

public class MigrationOptions
{
    public string OutputFormat { get; set; } = "json";
    public bool CompressFiles { get; set; } = true;
    public bool PartitionByDate { get; set; } = true;
    public string DateField { get; set; } = "_id";
}
