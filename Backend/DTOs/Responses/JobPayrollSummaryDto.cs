namespace CoachTracker.DTOs.Responses;

public class JobPayrollSummaryDto
{
    public string JobCode { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#3b78e7";
    public string TextColorHex { get; set; } = "#ffffff";
    public decimal DefaultPrice { get; set; }
    public int DoneCount { get; set; }
    public int PlannedCount { get; set; }
    public int OffCount { get; set; }
    public int SwappedCount { get; set; }       // ca đã đổi cho thầy khác dạy
    public double TotalDoneHours { get; set; }
    public decimal ActualIncome { get; set; }
    public decimal ProjectedIncome { get; set; }
}
