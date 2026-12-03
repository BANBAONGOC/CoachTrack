using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class PaymentRequest
{
    [Required(ErrorMessage = "Hãy chọn Job")]
    public string JobCode { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{4}-\d{2}$", ErrorMessage = "MonthKey phải có dạng yyyy-MM")]
    public string MonthKey { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Ngày nhận phải có dạng yyyy-MM-dd")]
    public string Date { get; set; } = string.Empty;

    [Range(1, 1_000_000_000, ErrorMessage = "Số tiền phải lớn hơn 0")]
    public decimal Amount { get; set; }

    [RegularExpression("^(CASH|TRANSFER)$", ErrorMessage = "Method phải là CASH hoặc TRANSFER")]
    public string Method { get; set; } = "TRANSFER";

    [StringLength(200)]
    public string? Note { get; set; }

    [Range(0, 500, ErrorMessage = "Số buổi của gói từ 0 đến 500")]
    public int Sessions { get; set; }
}
