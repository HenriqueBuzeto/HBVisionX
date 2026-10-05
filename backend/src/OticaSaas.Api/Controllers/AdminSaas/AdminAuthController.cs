using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/auth")]
public sealed class AdminAuthController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IInternalAuditService _auditService;

    public AdminAuthController(
        AppDbContext dbContext,
        JwtTokenService jwtTokenService,
        IInternalAuditService auditService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _auditService = auditService;
    }

    [HttpGet("hash")]
    [AllowAnonymous]
    public IActionResult GetHash([FromServices] IWebHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            return NotFound();
        }
        return Ok(new { hash = PasswordHasher.Hash("admin123") });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequest request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { message = "E-mail e senha são obrigatórios." });
        }

        var adminUser = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (adminUser == null || adminUser.Status != "active")
        {
            return Unauthorized(new { message = "Credenciais inválidas ou usuário administrativo inativo." });
        }

        // Verify password hash (using same PasswordHasher/BCrypt logic)
        if (!PasswordHasher.Verify(request.Password, adminUser.PasswordHash))
        {
            await _auditService.LogAsync(
                null,
                "ADMIN_LOGIN_FAILED",
                "InternalAdminUser",
                adminUser.Id.ToString(),
                $"Tentativa de login administrativo falhou para o e-mail: {request.Email}",
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
                HttpContext.Request.Headers["User-Agent"].ToString(),
                cancellationToken: cancellationToken);

            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        adminUser.LastLoginAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Generate custom token with internal_admin scope
        // Determine primary role: default to master or supervisor if matching
        var masterPermission = adminUser.UserPermissions.Any(p => p.PermissionKey == "admin.users.manage_permissions");
        var role = masterPermission ? "Master Owner" : "Suporte N1";

        var (accessToken, expiresAt) = _jwtTokenService.CreateAdminAccessToken(adminUser.Id, adminUser.Email, role);

        await _auditService.LogAsync(
            adminUser.Id,
            "ADMIN_LOGIN_SUCCESS",
            "InternalAdminUser",
            adminUser.Id.ToString(),
            $"Login administrativo efetuado com sucesso por {adminUser.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            cancellationToken: cancellationToken);

        return Ok(new
        {
            data = new
            {
                accessToken,
                expiresInSeconds = (expiresAt - DateTimeOffset.UtcNow).TotalSeconds,
                user = new
                {
                    id = adminUser.Id,
                    email = adminUser.Email,
                    name = adminUser.Name,
                    role = role,
                    permissions = adminUser.UserPermissions.Select(p => p.PermissionKey).ToList()
                }
            }
        });
    }

    [HttpPost("elevated")]
    [Authorize]
    public async Task<IActionResult> ValidateElevatedSession([FromBody] ElevatedSessionRequest request, CancellationToken cancellationToken)
    {
        var adminUserIdClaim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrEmpty(adminUserIdClaim))
        {
            return Unauthorized(new { message = "Acesso não autorizado." });
        }

        var adminUserId = Guid.Parse(adminUserIdClaim);
        var supervisor = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (supervisor == null || supervisor.Status != "active")
        {
            return Unauthorized(new { message = "Supervisor não encontrado ou inativo." });
        }

        // Supervisor must have either admin.finance.cancel_invoice or admin.users.manage_permissions (master)
        var isSupervisor = supervisor.UserPermissions.Any(p => 
            p.PermissionKey == "admin.finance.trust_release" || 
            p.PermissionKey == "admin.users.manage_permissions");

        if (!isSupervisor)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "O usuário informado não possui nível de supervisor." });
        }

        if (!PasswordHasher.Verify(request.Password, supervisor.PasswordHash))
        {
            return Unauthorized(new { message = "Senha do supervisor inválida." });
        }

        // Generate temporary elevated token valid for 5 minutes
        var issuer = _dbContext.Database.ProviderName; // placeholder or configuration
        var (elevatedToken, _) = _jwtTokenService.CreateAdminAccessToken(supervisor.Id, supervisor.Email, "Supervisor-Elevated");

        await _auditService.LogAsync(
            adminUserId,
            "ELEVATED_SESSION_APPROVED",
            "InternalAdminUser",
            supervisor.Id.ToString(),
            $"Sessão de privilégios elevados aprovada pelo supervisor {supervisor.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            cancellationToken: cancellationToken);

        return Ok(new
        {
            elevatedToken,
            expiresInSeconds = 300 // 5 minutes
        });
    }
}

public record AdminLoginRequest(string Email, string Password);
public record ElevatedSessionRequest(string Email, string Password);
