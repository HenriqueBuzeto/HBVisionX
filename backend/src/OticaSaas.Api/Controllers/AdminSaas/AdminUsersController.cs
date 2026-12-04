using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Common;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/users")]
[InternalAdminAuthorize]
public sealed class AdminUsersController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IInternalAuditService _auditService;

    public AdminUsersController(AppDbContext dbContext, IInternalAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    [HttpGet]
    [InternalAdminAuthorize("admin.users.view")]
    public async Task<IActionResult> ListUsers(CancellationToken cancellationToken)
    {
        var users = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .OrderBy(u => u.Name)
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.Email,
                u.Status,
                u.MfaEnabled,
                u.CreatedAt,
                u.LastLoginAt,
                Permissions = u.UserPermissions.Select(p => p.PermissionKey).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPost]
    [InternalAdminAuthorize("admin.users.create")]
    public async Task<IActionResult> CreateUser([FromBody] CreateAdminUserRequest request, CancellationToken cancellationToken)
    {
        var actorUserId = Guid.Parse(User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)!.Value);

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Nome, e-mail e senha são obrigatórios." });
        }

        var exists = await _dbContext.InternalAdminUsers.AnyAsync(u => u.Email == request.Email, cancellationToken);
        if (exists)
        {
            return BadRequest(new { message = "E-mail já cadastrado." });
        }

        var newUser = new InternalAdminUser
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Email = request.Email,
                PasswordHash = PasswordHasher.Hash(request.Password),
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow
            };

        if (request.Permissions != null && request.Permissions.Length > 0)
        {
            foreach (var perm in request.Permissions)
            {
                newUser.UserPermissions.Add(new InternalAdminUserPermission
                {
                    Id = Guid.NewGuid(),
                    InternalAdminUserId = newUser.Id,
                    PermissionKey = perm
                });
            }
        }

        _dbContext.InternalAdminUsers.Add(newUser);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "ADMIN_USER_CREATED",
            "InternalAdminUser",
            newUser.Id.ToString(),
            $"Criado novo usuário administrativo de suporte: {newUser.Name} ({newUser.Email})",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            newValues: new { newUser.Name, newUser.Email, permissions = request.Permissions },
            cancellationToken: cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { message = "Usuário administrativo criado com sucesso.", id = newUser.Id });
    }

    [HttpPut("{id:guid}/permissions")]
    [InternalAdminAuthorize("admin.users.manage_permissions")]
    public async Task<IActionResult> UpdatePermissions(Guid id, [FromBody] UpdatePermissionsRequest request, CancellationToken cancellationToken)
    {
        var actorUserId = Guid.Parse(User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)!.Value);

        var targetUser = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (targetUser == null)
        {
            return NotFound(new { message = "Usuário administrativo não encontrado." });
        }

        var oldPermissions = targetUser.UserPermissions.Select(p => p.PermissionKey).ToList();

        // Clear existing permissions
        _dbContext.InternalAdminUserPermissions.RemoveRange(targetUser.UserPermissions);

        // Add new permissions
        if (request.Permissions != null)
        {
            foreach (var perm in request.Permissions.Distinct())
            {
                _dbContext.InternalAdminUserPermissions.Add(new InternalAdminUserPermission
                {
                    Id = Guid.NewGuid(),
                    InternalAdminUserId = targetUser.Id,
                    PermissionKey = perm
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "ADMIN_USER_PERMISSIONS_UPDATED",
            "InternalAdminUser",
            targetUser.Id.ToString(),
            $"Permissões atualizadas para o usuário administrativo {targetUser.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            oldValues: oldPermissions,
            newValues: request.Permissions,
            cancellationToken: cancellationToken);

        return Ok(new { message = "Permissões atualizadas com sucesso." });
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangeOwnPassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var adminUserIdClaim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(adminUserIdClaim) || !Guid.TryParse(adminUserIdClaim, out var adminUserId))
        {
            return Unauthorized(new { message = "Não autenticado." });
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return BadRequest(new { message = "A nova senha deve possuir no mínimo 6 caracteres." });
        }

        var adminUser = await _dbContext.InternalAdminUsers.FirstOrDefaultAsync(u => u.Id == adminUserId, cancellationToken);
        if (adminUser == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        adminUser.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            adminUserId,
            "ADMIN_PASSWORD_CHANGED",
            "InternalAdminUser",
            adminUser.Id.ToString(),
            $"Senha alterada com sucesso pelo próprio administrador {adminUser.Email}",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            cancellationToken: cancellationToken);

        return Ok(new { message = "Senha alterada com sucesso!" });
    }

    [HttpPut("{id:guid}")]
    [InternalAdminAuthorize("admin.users.manage_permissions")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateAdminUserRequest request, CancellationToken cancellationToken)
    {
        var actorUserIdClaim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Guid.TryParse(actorUserIdClaim, out var actorUserId);

        var targetUser = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (targetUser == null)
        {
            return NotFound(new { message = "Usuário administrativo não encontrado." });
        }

        var oldName = targetUser.Name;
        var oldStatus = targetUser.Status;
        var oldPermissions = targetUser.UserPermissions.Select(p => p.PermissionKey).ToList();

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            targetUser.Name = request.Name.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var validStatus = request.Status.ToLower().Trim();
            if (validStatus == "active" || validStatus == "blocked")
            {
                targetUser.Status = validStatus;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.NewPassword) && request.NewPassword.Length >= 6)
        {
            targetUser.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        }

        if (request.Permissions != null)
        {
            _dbContext.InternalAdminUserPermissions.RemoveRange(targetUser.UserPermissions);
            foreach (var perm in request.Permissions.Distinct())
            {
                if (!string.IsNullOrWhiteSpace(perm))
                {
                    _dbContext.InternalAdminUserPermissions.Add(new InternalAdminUserPermission
                    {
                        Id = Guid.NewGuid(),
                        InternalAdminUserId = targetUser.Id,
                        PermissionKey = perm.Trim()
                    });
                }
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "ADMIN_USER_UPDATED",
            "InternalAdminUser",
            targetUser.Id.ToString(),
            $"Cadastro e permissões do usuário administrativo {targetUser.Name} ({targetUser.Email}) foram atualizados.",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            oldValues: new { Name = oldName, Status = oldStatus, Permissions = oldPermissions },
            newValues: new { Name = targetUser.Name, Status = targetUser.Status, Permissions = request.Permissions },
            cancellationToken: cancellationToken);

        return Ok(new { message = "Dados e permissões do usuário atualizados com sucesso!" });
    }
}

public record CreateAdminUserRequest(string Name, string Email, string Password, string[] Permissions);
public record UpdateAdminUserRequest(string? Name, string? Status, string? NewPassword, string[]? Permissions);
public record UpdatePermissionsRequest(string[] Permissions);
public record ChangePasswordRequest(string NewPassword);
