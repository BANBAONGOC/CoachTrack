using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoachTracker.Models;
using Microsoft.IdentityModel.Tokens;

namespace CoachTracker.Auth;

public class TokenService
{
    private readonly JwtSettings _settings;

    public TokenService(JwtSettings settings)
    {
        _settings = settings;
    }

    public (string Token, DateTime ExpiresAt) Create(User user, bool rememberMe)
    {
        var days = rememberMe ? _settings.RememberDays : _settings.ExpiresDays;
        var expires = DateTime.UtcNow.AddDays(Math.Max(1, days));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id!),
            new Claim(ClaimTypes.Name, user.Username)
        };
        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims,
            expires: expires, signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
