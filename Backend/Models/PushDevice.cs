using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

/// <summary>1 điện thoại / trình duyệt đã bật nhận thông báo.</summary>
public class PushDevice
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;   // địa chỉ đẩy do Apple / Google cấp, duy nhất
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty; // VD "iPhone", "Android", "Máy tính"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Cài đặt thông báo của 1 tài khoản (Id = UserId).</summary>
public class PushSettings
{
    [BsonId]
    public string UserId { get; set; } = string.Empty;
    public bool Morning { get; set; } = true;        // 5h sáng: lịch dạy hôm nay
    public bool BeforeShift { get; set; } = true;    // trước mỗi ca
    public int BeforeMinutes { get; set; } = 60;
}

/// <summary>Đã gửi thông báo nào — để không gửi trùng (tự xóa sau 10 ngày).</summary>
public class NotificationLog
{
    [BsonId]
    public string Key { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Cấu hình chung của app lưu trong MongoDB (VD: khóa VAPID gửi thông báo).</summary>
public class AppConfig
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
}
