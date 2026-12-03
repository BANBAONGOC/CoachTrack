using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

/// <summary>Tài khoản đăng nhập. Mỗi tài khoản có dữ liệu riêng (Job, lịch, chấm công, tiền).</summary>
public class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Username { get; set; } = string.Empty;      // luôn lưu chữ thường, duy nhất
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;  // PBKDF2, không lưu mật khẩu gốc
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
