using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class CloseMonthRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{2}$", ErrorMessage = "MonthKey phải có dạng yyyy-MM")]
    public string MonthKey { get; set; } = string.Empty;
}
