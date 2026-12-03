namespace CoachTracker.DTOs.Responses;

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
    /// <summary>Số bản ghi cũ vừa được gán cho tài khoản (chỉ tài khoản đầu tiên).</summary>
    public long ClaimedRecords { get; set; }
}
