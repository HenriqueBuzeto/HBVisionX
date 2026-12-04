using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OticaSaas.Api.Common;

public sealed class JwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string token, DateTimeOffset expiresAt) CreateAccessToken(Guid userId, Guid tenantId, string email, string? role = null, bool mfaVerified = false)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "OticaSaas";
        var audience = _configuration["Jwt:Audience"] ?? "OticaSaas";
        var signingKey = _configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey não configurado");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(15);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
        };

        if (!string.IsNullOrWhiteSpace(role))
        {
            claims.Add(new("role", role));
        }

        if (mfaVerified) claims.Add(new("mfa_verified", "true"));

        var jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        var token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return (token, expires);
    }
    public (string token, DateTimeOffset expiresAt) CreateAdminAccessToken(Guid userId, string email, string? role = null)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "OticaSaas";
        var audience = _configuration["Jwt:Audience"] ?? "OticaSaas";
        var signingKey = _configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey não configurado");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(15);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new("admin", "true"),
            new("scope", "internal_admin"),
            new(ClaimTypes.Role, role ?? "Master Owner")
        };

        if (!string.IsNullOrWhiteSpace(role))
        {
            claims.Add(new("role", role));
        }

        var jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        var token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return (token, expires);
    }

    public static string CreateRefreshToken()
    {
        return Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }

    public static string HashRefreshToken(string token)
    {
        return "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
