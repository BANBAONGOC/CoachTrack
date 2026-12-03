namespace CoachTracker.DTOs.Responses;

public class MonthlySummaryResponse
{
    public string MonthKey { get; set; } = string.Empty;
    public int? WeekFilter { get; set; }
    public int TotalDoneShifts { get; set; }
    public int TotalActiveShifts { get; set; }
    public int TotalSwappedShifts { get; set; }
    public double TotalDoneHours { get; set; }
    public decimal TotalActualIncome { get; set; }
    public decimal TotalProjectedIncome { get; set; }
    public List<JobPayrollSummaryDto> Breakdown { get; set; } = new();
}
