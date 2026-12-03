using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

/// <summary>Một lần nhận tiền công của 1 Job.</summary>
public class Payment
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public string JobCode { get; set; } = string.Empty;
    public string MonthKey { get; set; } = string.Empty;   // Tháng được tính, VD "2026-12"
    public string Date { get; set; } = string.Empty;       // Ngày nhận tiền, VD "2026-12-05"
    public decimal Amount { get; set; }
    public string Method { get; set; } = "TRANSFER";       // "CASH" | "TRANSFER"
    public string Note { get; set; } = string.Empty;

    // Chỉ dùng cho Job trả trước: số buổi của gói vừa nhận tiền (0 = không phải gói)
    public int Sessions { get; set; }

    // Khoản tiền xác nhận cho Job đã chốt (null = ghi nhận tự do / tiền gói)
    public string? ClosingId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
