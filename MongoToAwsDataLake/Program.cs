using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoToAwsDataLake.Models;
using MongoToAwsDataLake.Services;

namespace MongoToAwsDataLake;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.WriteLine("MongoDB to AWS Data Lake Migration Tool");
        Console.WriteLine("=========================================\n");

        try
        {
            // Build configuration
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddEnvironmentVariables()
                .Build();

            var migrationConfig = new MigrationConfig();
            configuration.Bind(migrationConfig);

            // Validate configuration
            ValidateConfiguration(migrationConfig);

            // Setup dependency injection
            var serviceProvider = ConfigureServices(migrationConfig);

            // Run migration
            var migrationService = serviceProvider.GetRequiredService<DataMigrationService>();
            var result = await migrationService.MigrateAsync();

            // Display results
            DisplayResults(result);

            return result.IsSuccessful ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\nFatal Error: {ex.Message}");
            Console.ResetColor();

            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
            }

            Console.WriteLine($"\nStack Trace:\n{ex.StackTrace}");
            return 1;
        }
    }

    private static void ValidateConfiguration(MigrationConfig config)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(config.MongoDB.ConnectionString))
            errors.Add("MongoDB.ConnectionString is required");

        if (string.IsNullOrWhiteSpace(config.MongoDB.DatabaseName))
            errors.Add("MongoDB.DatabaseName is required");

        if (string.IsNullOrWhiteSpace(config.MongoDB.CollectionName))
            errors.Add("MongoDB.CollectionName is required");

        if (string.IsNullOrWhiteSpace(config.AWS.S3BucketName))
            errors.Add("AWS.S3BucketName is required");

        if (string.IsNullOrWhiteSpace(config.AWS.Region))
            errors.Add("AWS.Region is required");

        if (errors.Any())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Configuration Errors:");
            foreach (var error in errors)
            {
                Console.WriteLine($"  - {error}");
            }
            Console.ResetColor();
            throw new InvalidOperationException("Invalid configuration. Please check appsettings.json");
        }
    }

    private static ServiceProvider ConfigureServices(MigrationConfig config)
    {
        var services = new ServiceCollection();

        // Add logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Register configuration
        services.AddSingleton(config);

        // Register AWS S3 client
        services.AddSingleton<IAmazonS3>(sp =>
        {
            var s3Config = new AmazonS3Config
            {
                RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(config.AWS.Region)
            };

            return new AmazonS3Client(s3Config);
        });

        // Register services
        services.AddSingleton<MongoDbService>();
        services.AddSingleton<AwsS3Service>();
        services.AddSingleton<DataMigrationService>();

        return services.BuildServiceProvider();
    }

    private static void DisplayResults(MigrationResult result)
    {
        Console.WriteLine("\n=========================================");
        Console.WriteLine("Migration Results");
        Console.WriteLine("=========================================");
        Console.WriteLine($"Start Time:           {result.StartTime:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($"End Time:             {result.EndTime:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($"Duration:             {result.Duration.TotalSeconds:F2} seconds");
        Console.WriteLine($"Total Documents:      {result.TotalDocuments:N0}");
        Console.WriteLine($"Successful:           {result.SuccessfulDocuments:N0}");
        Console.WriteLine($"Failed:               {result.FailedDocuments:N0}");
        Console.WriteLine($"Files Created:        {result.FilesCreated:N0}");

        if (result.TotalDocuments > 0)
        {
            var throughput = result.TotalDocuments / result.Duration.TotalSeconds;
            Console.WriteLine($"Throughput:           {throughput:F2} documents/second");
        }

        if (result.Errors.Any())
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nErrors:");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"  - {error}");
            }
            Console.ResetColor();
        }

        if (result.IsSuccessful)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n✓ Migration completed successfully!");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n✗ Migration completed with errors");
            Console.ResetColor();
        }

        Console.WriteLine("=========================================\n");
    }
}
