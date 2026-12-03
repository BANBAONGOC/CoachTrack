using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

/// <summary>Thông tin đăng ký nhận thông báo do trình duyệt cấp (PushSubscription.toJSON()).</summary>
public class PushSubscribeRequest
{
    [Required] public string Endpoint { get; set; } = string.Empty;
    public PushKeys Keys { get; set; } = new();
    [StringLength(60)] public string? DeviceName { get; set; }
}

public class PushKeys
{
    [Required] public string P256dh { get; set; } = string.Empty;
    [Required] public string Auth { get; set; } = string.Empty;
}

public class PushUnsubscribeRequest
{
    [Required] public string Endpoint { get; set; } = string.Empty;
}

public class PushSettingsRequest
{
    public bool Morning { get; set; } = true;
    public bool BeforeShift { get; set; } = true;
    [Range(15, 180, ErrorMessage = "Báo trước từ 15 đến 180 phút")]
    public int BeforeMinutes { get; set; } = 60;
}
