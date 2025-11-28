namespace MongoToAwsDataLake.Models;

public class MigrationResult
{
    public long TotalDocuments { get; set; }
    public long SuccessfulDocuments { get; set; }
    public long FailedDocuments { get; set; }
    public int FilesCreated { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration => EndTime - StartTime;
    public List<string> Errors { get; set; } = new();

    public bool IsSuccessful => FailedDocuments == 0 && TotalDocuments == SuccessfulDocuments;
}
