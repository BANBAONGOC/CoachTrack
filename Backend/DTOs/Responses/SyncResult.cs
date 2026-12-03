namespace CoachTracker.DTOs.Responses;

public class SyncResult
{
    public int InsertedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int RemovedCount { get; set; }
}
