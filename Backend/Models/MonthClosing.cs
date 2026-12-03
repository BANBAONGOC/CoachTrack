using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

/// <summary>Tháng đã chốt công — lịch tháng đó bị khóa không cho sửa.</summary>
public class MonthClosing
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public string MonthKey { get; set; } = string.Empty;
    public DateTime ClosedAt { get; set; } = DateTime.UtcNow;
    public decimal TotalExpected { get; set; }
    public decimal TotalReceived { get; set; }
}
