using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Backend.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Services;

public class JwtService
{
    private readonly IConfiguration _cfg;
    private readonly JwtSecurityTokenHandler _handler = new();
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expiresMinutes;

    public JwtService(IConfiguration cfg, IOptionsMonitor<JwtOptions> opt)
    {
        _cfg = cfg;
        _issuer = opt.CurrentValue.Issuer;
        _audience = opt.CurrentValue.Audience;
        _expiresMinutes = opt.CurrentValue.ExpiresMinutes;
    }

    public string GenerateAccessToken(User user)
    {
        var secret = _cfg["JWT_SECRET"] ?? "dev_super_secret_key_change_me";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_expiresMinutes),
            signingCredentials: cred
        );

        return _handler.WriteToken(token);
    }
}

public class JwtOptions
{
    public string Issuer { get; set; } = "BasketWeb";
    public string Audience { get; set; } = "BasketWebClients";
    public int ExpiresMinutes { get; set; } = 30;
}
