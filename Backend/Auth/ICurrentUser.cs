namespace CoachTracker.Auth;

/// <summary>Tài khoản đang gọi API (lấy từ token đăng nhập).</summary>
public interface ICurrentUser
{
    /// <summary>Id tài khoản; ném UnauthorizedAccessException nếu chưa đăng nhập.</summary>
    string Id { get; }
}
