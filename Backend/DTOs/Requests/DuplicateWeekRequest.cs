using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class DuplicateWeekRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{2}$", ErrorMessage = "MonthKey phải có dạng yyyy-MM")]
    public string MonthKey { get; set; } = string.Empty;
    [Range(1, 6)]
    public int SourceWeek { get; set; } = 1;
    [Range(0, 6, ErrorMessage = "TargetWeek: 0 = tất cả các tuần, 1-6 = tuần cụ thể")]
    public int TargetWeek { get; set; } = 2;
}
