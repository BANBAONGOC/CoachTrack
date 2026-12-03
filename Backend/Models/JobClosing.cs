using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

/// <summary>
/// Chốt công 1 Job trong 1 tháng: chụp lại số buổi và số tiền phải nhận tại thời điểm chốt.
/// Sau khi chốt, Job chuyển sang "Chờ thanh toán" cho tới khi nhận đủ tiền.
/// </summary>
public class JobClosing
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public string JobCode { get; set; } = string.Empty;
    public string MonthKey { get; set; } = string.Empty;
    public int DoneCount { get; set; }              // Số buổi đã dạy lúc chốt
    public decimal CalculatedAmount { get; set; }   // Số tiền app tự tính lúc chốt
    public decimal Amount { get; set; }             // Số tiền chốt (có thể sửa: thưởng / trừ)
    public string Note { get; set; } = string.Empty;
    public DateTime ClosedAt { get; set; } = DateTime.UtcNow;
}
