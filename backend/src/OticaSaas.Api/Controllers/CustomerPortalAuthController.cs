using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/customer-auth")]
public sealed class CustomerPortalAuthController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly JwtTokenService _jwtTokenService;
    private readonly PublicTrackingRateLimiter _rateLimiter;
    private readonly OticaSaas.Application.Services.Security.SecurityService _securityService;

    public CustomerPortalAuthController(
        AppDbContext dbContext,
        JwtTokenService jwtTokenService,
        PublicTrackingRateLimiter rateLimiter,
        OticaSaas.Application.Services.Security.SecurityService securityService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _rateLimiter = rateLimiter;
        _securityService = securityService;
    }

    private static string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] CustomerLoginRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var rateLimitKey = $"login_limit_{ipAddress}_{request.Email}";
        if (!_rateLimiter.TryConsume(rateLimitKey, 5, TimeSpan.FromMinutes(1)))
        {
            return StatusCode(429, "Muitas tentativas. Tente novamente mais tarde.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("E-mail e senha são obrigatórios.");
        }

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);

        if (account == null || !account.IsActive)
        {
            return Unauthorized("Credenciais inválidas.");
        }

        if (!account.EmailConfirmed)
        {
            return BadRequest("E-mail não confirmado.");
        }

        if (await _securityService.IsLockedOutAsync(account, cancellationToken))
        {
            return StatusCode(423, "Conta bloqueada temporariamente.");
        }

        if (!PasswordHasher.Verify(request.Password, account.PasswordHash))
        {
            var userAgentStr = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";
            await _securityService.RegisterFailedAttemptAsync(account, ipAddress, userAgentStr, cancellationToken);
            return Unauthorized("Credenciais inválidas.");
        }

        await _securityService.ResetFailedAttemptsAsync(account, cancellationToken);

        account.LastLoginAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(account.CustomerId, account.TenantId, account.Email, "customer");

        var rawRefreshToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        var refreshTokenHash = HashToken(rawRefreshToken);

        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        var refreshTokenEntity = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = account.TenantId,
            CustomerPortalAccountId = account.Id,
            TokenHash = refreshTokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAt = DateTimeOffset.UtcNow,
            DeviceInfo = userAgent,
            IpAddress = ipAddress
        };

        _dbContext.CustomerPortalRefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            RefreshToken = rawRefreshToken
        });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var rateLimitKey = $"forgot_limit_{ipAddress}_{request.Email}";
        if (!_rateLimiter.TryConsume(rateLimitKey, 5, TimeSpan.FromMinutes(1)))
        {
            return StatusCode(429, "Muitas tentativas de recuperação de senha. Tente novamente mais tarde.");
        }

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);

        if (account == null)
        {
            // Retorna Ok genérico para evitar enumeração de contas
            return Ok(new { message = "Se o e-mail existir, um link de recuperação foi enviado." });
        }

        var rawToken = Guid.NewGuid().ToString("N");
        account.PasswordResetTokenHash = HashToken(rawToken);
        account.PasswordResetRequestedAt = DateTimeOffset.UtcNow;
        account.PasswordResetExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Retornamos o token no response apenas para fins de teste de API/QA nesta fase
        return Ok(new
        {
            message = "Se o e-mail existir, um link de recuperação foi enviado.",
            token = rawToken
        });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var rateLimitKey = $"reset_limit_{ipAddress}";
        if (!_rateLimiter.TryConsume(rateLimitKey, 5, TimeSpan.FromMinutes(1)))
        {
            return StatusCode(429, "Muitas tentativas. Tente novamente mais tarde.");
        }

        if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest("Token e nova senha são obrigatórios.");
        }

        var tokenHash = HashToken(request.Token);
        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(x => x.PasswordResetTokenHash == tokenHash, cancellationToken);

        if (account == null || account.PasswordResetExpiresAt < DateTimeOffset.UtcNow)
        {
            return BadRequest("Token inválido ou expirado.");
        }

        account.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        account.PasswordResetTokenHash = null;
        account.PasswordResetRequestedAt = null;
        account.PasswordResetExpiresAt = null;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Senha alterada com sucesso." });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] PortalLogoutRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest("Refresh token é obrigatório.");
        }

        var tokenHash = HashToken(request.RefreshToken);
        var session = await _dbContext.CustomerPortalRefreshTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.RevokedAt == null, cancellationToken);

        if (session != null)
        {
            session.RevokedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new { message = "Logout efetuado com sucesso." });
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var customerIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(customerIdClaim, out var customerId))
        {
            return Unauthorized();
        }

        var account = await _dbContext.CustomerPortalAccounts
            .FirstOrDefaultAsync(x => x.CustomerId == customerId, cancellationToken);

        if (account == null)
        {
            return Unauthorized();
        }

        var activeSessions = await _dbContext.CustomerPortalRefreshTokens
            .Where(x => x.CustomerPortalAccountId == account.Id && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Todas as sessões foram revogadas." });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] PortalRefreshRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(request.RefreshToken);
        var token = await _dbContext.CustomerPortalRefreshTokens
            .Include(t => t.CustomerPortalAccount)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (token == null || token.ExpiresAt < DateTimeOffset.UtcNow || token.RevokedAt != null)
        {
            if (token != null)
            {
                var audit = new SecurityAuditEvent
                {
                    Id = Guid.NewGuid(),
                    TenantId = token.TenantId,
                    EventName = "token_reuse",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
                    UserAgent = Request.Headers["User-Agent"].ToString() ?? "Unknown",
                    Details = "Tentativa de reuso de token de refresh já expirado ou revogado.",
                    Severity = "critical",
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.SecurityAuditEvents.Add(audit);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            return Unauthorized("Token inválido.");
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = Request.Headers["User-Agent"].ToString() ?? "Unknown";

        var risk = await _securityService.AssessSessionRiskAsync(token, request.DeviceFingerprint, ip, userAgent, cancellationToken);
        if (risk == "High Risk")
        {
            return Unauthorized("Sessão revogada por anomalia de segurança.");
        }

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(token.CustomerPortalAccount!.CustomerId, token.TenantId, token.CustomerPortalAccount.Email, "customer");
        var rawRefreshToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        var newHash = HashToken(rawRefreshToken);

        var newToken = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = token.TenantId,
            CustomerPortalAccountId = token.CustomerPortalAccountId,
            TokenHash = newHash,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAt = DateTimeOffset.UtcNow,
            DeviceInfo = userAgent,
            IpAddress = ip,
            DeviceFingerprint = request.DeviceFingerprint,
            LastSeenAt = DateTimeOffset.UtcNow
        };

        token.RevokedAt = DateTimeOffset.UtcNow;
        token.ReplacedByTokenId = newToken.Id;

        _dbContext.CustomerPortalRefreshTokens.Add(newToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            RefreshToken = rawRefreshToken
        });
    }
}

public sealed class CustomerLoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class PortalLogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed class PortalRefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
    public string DeviceFingerprint { get; set; } = string.Empty;
}
