using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public sealed class SupervisorApprovalService
{
    private readonly AppDbContext _dbContext;
    private readonly IInternalAuditService _auditService;

    public SupervisorApprovalService(AppDbContext dbContext, IInternalAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<SupervisorApprovalResult> ChallengeAsync(
        string email,
        string password,
        string actionName,
        string description,
        string ipAddress,
        string userAgent,
        CancellationToken cancellationToken)
    {
        var supervisor = await _dbContext.InternalAdminUsers
            .Include(u => u.UserPermissions)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (supervisor == null || supervisor.Status != "active")
        {
            return new SupervisorApprovalResult { Success = false, ErrorMessage = "Supervisor não encontrado ou inativo." };
        }

        // Verify password
        if (!BCrypt.Net.BCrypt.Verify(password, supervisor.PasswordHash))
        {
            return new SupervisorApprovalResult { Success = false, ErrorMessage = "Senha de supervisor inválida." };
        }

        // Verify if supervisor has administrative permissions
        var hasPermission = supervisor.UserPermissions.Any(p => 
            p.PermissionKey == "admin.finance.trust_release" || 
            p.PermissionKey == "admin.tenants.manage" ||
            p.PermissionKey == "admin.dashboard.view" // Master access fallback check
        );

        if (!hasPermission)
        {
            return new SupervisorApprovalResult { Success = false, ErrorMessage = "Este usuário não possui a permissão requerida de supervisor/master." };
        }

        // Log the approval event
        await _auditService.LogAsync(
            adminUserId: supervisor.Id,
            action: $"SUPERVISOR_APPROVED_{actionName.ToUpperInvariant()}",
            targetEntity: "InternalAdminUser",
            targetId: supervisor.Id.ToString(),
            description: $"Supervisor '{supervisor.Name}' aprovou: {description}",
            ipAddress: ipAddress,
            userAgent: userAgent,
            cancellationToken: cancellationToken
        );

        return new SupervisorApprovalResult
        {
            Success = true,
            SupervisorUserId = supervisor.Id,
            SupervisorName = supervisor.Name
        };
    }
}

public sealed class SupervisorApprovalResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid? SupervisorUserId { get; set; }
    public string? SupervisorName { get; set; }
}
