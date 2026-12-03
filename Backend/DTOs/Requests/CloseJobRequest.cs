using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class CloseJobRequest
{
    [Required(ErrorMessage = "Hãy chọn Job")]
    public string JobCode { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{4}-\d{2}$", ErrorMessage = "MonthKey phải có dạng yyyy-MM")]
    public string MonthKey { get; set; } = string.Empty;

    // Bỏ trống = dùng số tiền app tự tính
    [Range(0, 1_000_000_000, ErrorMessage = "Số tiền chốt không hợp lệ")]
    public decimal? Amount { get; set; }

    [StringLength(200)]
    public string? Note { get; set; }
}
