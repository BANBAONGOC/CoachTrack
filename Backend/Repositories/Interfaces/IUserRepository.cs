using CoachTracker.Models;

namespace CoachTracker.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string id);
    Task<User?> GetByUsernameAsync(string username);
    Task<long> CountAsync();
    Task CreateAsync(User user);
    Task UpdatePasswordAsync(string id, string passwordHash);
    Task UpdateDisplayNameAsync(string id, string displayName);
    /// <summary>Gán toàn bộ dữ liệu cũ (chưa có chủ) cho tài khoản này.</summary>
    Task<long> ClaimOrphanDataAsync(string userId);
}
