# MongoDB to AWS Data Lake Migration Tool

A C# application that migrates documents from MongoDB to an AWS S3 data lake with support for batching, compression, and date-based partitioning.

## Features

- **Batch Processing**: Efficiently processes large datasets in configurable batches
- **Compression**: Optional GZIP compression to reduce storage costs
- **Date-Based Partitioning**: Automatically organizes data by date for better query performance
- **Progress Tracking**: Real-time logging and detailed migration statistics
- **Error Handling**: Comprehensive error tracking and recovery
- **Configurable**: Flexible configuration via JSON files or environment variables

## Architecture

```
MongoToAwsDataLake/
├── Models/
│   ├── MigrationConfig.cs      # Configuration models
│   └── MigrationResult.cs      # Result tracking
├── Services/
│   ├── MongoDbService.cs       # MongoDB operations
│   ├── AwsS3Service.cs         # AWS S3 operations
│   └── DataMigrationService.cs # Migration orchestration
└── Program.cs                  # Application entry point
```

## Prerequisites

- .NET 8.0 SDK or later
- MongoDB instance (local or remote)
- AWS Account with S3 access
- AWS credentials configured (via AWS CLI, environment variables, or IAM role)

## Setup

### 1. Install .NET SDK

Download and install the .NET 8.0 SDK from [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download)

### 2. Configure AWS Credentials

Option A: Using AWS CLI
```bash
aws configure
```

Option B: Using Environment Variables
```bash
export AWS_ACCESS_KEY_ID=your_access_key
export AWS_SECRET_ACCESS_KEY=your_secret_key
export AWS_REGION=us-east-1
```

Option C: Using IAM Role (recommended for EC2/ECS)
- Attach an IAM role with S3 permissions to your compute instance

### 3. Create Configuration File

Copy the example configuration file and update with your settings:

```bash
cd MongoToAwsDataLake
cp appsettings.example.json appsettings.json
```

Edit `appsettings.json`:

```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "myDatabase",
    "CollectionName": "myCollection",
    "BatchSize": 1000
  },
  "AWS": {
    "Region": "us-east-1",
    "S3BucketName": "my-data-lake-bucket",
    "S3KeyPrefix": "mongodb-migration/",
    "ProfileName": ""
  },
  "Migration": {
    "OutputFormat": "json",
    "CompressFiles": true,
    "PartitionByDate": true,
    "DateField": "_id"
  }
}
```

### 4. Create S3 Bucket

```bash
aws s3 mb s3://my-data-lake-bucket --region us-east-1
```

## Configuration Options

### MongoDB Settings

| Property | Description | Default |
|----------|-------------|---------|
| `ConnectionString` | MongoDB connection string | Required |
| `DatabaseName` | Database name | Required |
| `CollectionName` | Collection name | Required |
| `BatchSize` | Number of documents per batch | 1000 |

### AWS Settings

| Property | Description | Default |
|----------|-------------|---------|
| `Region` | AWS region | us-east-1 |
| `S3BucketName` | S3 bucket name | Required |
| `S3KeyPrefix` | Prefix for S3 keys | mongodb-migration/ |
| `ProfileName` | AWS profile name (optional) | "" |

### Migration Settings

| Property | Description | Default |
|----------|-------------|---------|
| `OutputFormat` | Output format (currently json) | json |
| `CompressFiles` | Enable GZIP compression | true |
| `PartitionByDate` | Enable date-based partitioning | true |
| `DateField` | Field to use for date partitioning | _id |

## Usage

### Build the Application

```bash
cd MongoToAwsDataLake
dotnet build
```

### Run the Migration

```bash
dotnet run
```

### Example Output

```
MongoDB to AWS Data Lake Migration Tool
=========================================

Successfully connected to MongoDB: myDatabase.myCollection
Total documents in collection: 50000
S3 bucket 'my-data-lake-bucket' exists
Yielding batch of 1000 documents (Total processed: 1000)
Successfully uploaded batch 1 to S3
Yielding batch of 1000 documents (Total processed: 2000)
Successfully uploaded batch 2 to S3
...

=========================================
Migration Results
=========================================
Start Time:           2025-11-28 12:00:00 UTC
End Time:             2025-11-28 12:05:30 UTC
Duration:             330.45 seconds
Total Documents:      50,000
Successful:           50,000
Failed:               0
Files Created:        50
Throughput:           151.29 documents/second

✓ Migration completed successfully!
=========================================
```

## Data Organization

### Without Date Partitioning

```
s3://my-data-lake-bucket/
└── mongodb-migration/
    ├── myCollection_batch_000001_2025-11-28-120000.json.gz
    ├── myCollection_batch_000002_2025-11-28-120015.json.gz
    └── ...
```

### With Date Partitioning

```
s3://my-data-lake-bucket/
└── mongodb-migration/
    ├── 2025/11/28/
    │   ├── myCollection_batch_000001_2025-11-28-120000.json.gz
    │   └── myCollection_batch_000002_2025-11-28-120015.json.gz
    ├── 2025/11/27/
    │   └── myCollection_batch_000003_2025-11-27-143000.json.gz
    └── ...
```

## Advanced Usage

### Using Environment Variables

You can override configuration settings using environment variables:

```bash
export MongoDB__ConnectionString="mongodb://prod-server:27017"
export MongoDB__DatabaseName="production"
export MongoDB__CollectionName="events"
export AWS__S3BucketName="prod-data-lake"
export AWS__Region="us-west-2"

dotnet run
```

### Running as a Docker Container

Create a `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MongoToAwsDataLake/*.csproj .
RUN dotnet restore
COPY MongoToAwsDataLake/ .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MongoToAwsDataLake.dll"]
```

Build and run:

```bash
docker build -t mongo-to-s3-migration .
docker run -v $(pwd)/appsettings.json:/app/appsettings.json \
  -e AWS_ACCESS_KEY_ID=$AWS_ACCESS_KEY_ID \
  -e AWS_SECRET_ACCESS_KEY=$AWS_SECRET_ACCESS_KEY \
  mongo-to-s3-migration
```

## Querying Data in AWS

### Using AWS Athena

1. Create a table in Athena:

```sql
CREATE EXTERNAL TABLE mongodb_data (
  data STRING
)
PARTITIONED BY (
  year STRING,
  month STRING,
  day STRING
)
ROW FORMAT SERDE 'org.openx.data.jsonserde.JsonSerDe'
LOCATION 's3://my-data-lake-bucket/mongodb-migration/';
```

2. Load partitions:

```sql
MSCK REPAIR TABLE mongodb_data;
```

3. Query the data:

```sql
SELECT * FROM mongodb_data
WHERE year = '2025' AND month = '11' AND day = '28'
LIMIT 10;
```

### Using AWS Glue

Create a Glue Crawler to automatically catalog your data:

```bash
aws glue create-crawler \
  --name mongodb-migration-crawler \
  --role AWSGlueServiceRole \
  --database-name mongodb_db \
  --targets S3Targets=[{Path=s3://my-data-lake-bucket/mongodb-migration/}]
```

## Performance Tuning

### Batch Size

- **Small batches (100-500)**: Better for memory-constrained environments
- **Medium batches (1000-5000)**: Balanced performance
- **Large batches (5000+)**: Maximum throughput, higher memory usage

### Compression

- **Enabled**: Reduces storage costs by 60-80%, slightly slower upload
- **Disabled**: Faster upload, higher storage costs

### Parallel Processing

For very large datasets, consider running multiple instances with filters:

```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "myDatabase",
    "CollectionName": "myCollection",
    "Filter": "{ \"createdAt\": { \"$gte\": \"2025-01-01\", \"$lt\": \"2025-02-01\" } }"
  }
}
```

## Troubleshooting

### Connection Issues

**MongoDB Connection Failed**
- Verify connection string format
- Check network connectivity
- Ensure MongoDB is running
- Verify authentication credentials

**AWS S3 Access Denied**
- Verify AWS credentials are configured
- Check IAM permissions (s3:PutObject, s3:ListBucket)
- Ensure bucket exists and region is correct

### Performance Issues

**Slow Upload Speed**
- Increase batch size
- Disable compression for faster uploads
- Check network bandwidth
- Use AWS regions closer to your location

**Out of Memory**
- Reduce batch size
- Process collections in smaller chunks
- Increase available memory

## IAM Policy

Minimum required IAM policy for the application:

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Action": [
        "s3:PutObject",
        "s3:GetObject",
        "s3:ListBucket"
      ],
      "Resource": [
        "arn:aws:s3:::my-data-lake-bucket",
        "arn:aws:s3:::my-data-lake-bucket/*"
      ]
    }
  ]
}
```

## License

MIT License

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Support

For issues and questions, please open an issue on the GitHub repository.
