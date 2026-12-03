using System.Security.Cryptography;

namespace CoachTracker.Auth;

public class JwtSettings
{
    public string Issuer { get; set; } = "CoachTracker";
    public string Audience { get; set; } = "CoachTracker";
    public int ExpiresDays { get; set; } = 1;      // Không tick "Ghi nhớ đăng nhập"
    public int RememberDays { get; set; } = 90;    // Có tick "Ghi nhớ đăng nhập" (3 tháng)

    // Khóa ký token. Để trống trong appsettings => tự tạo 1 lần và lưu ở file jwt-secret.key (không đưa lên git).
    public string Key { get; set; } = string.Empty;

    public static string LoadOrCreateKey(string? configuredKey, string contentRoot)
    {
        if (!string.IsNullOrWhiteSpace(configuredKey) && configuredKey.Length >= 32)
            return configuredKey;

        var path = Path.Combine(contentRoot, "jwt-secret.key");
        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path).Trim();
            if (existing.Length >= 32) return existing;
        }

        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        File.WriteAllText(path, key);
        return key;
    }
}
