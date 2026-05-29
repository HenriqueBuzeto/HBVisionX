// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Avaliador mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public sealed class PermissionEvaluator
{
    private readonly AppDbContext _dbContext;

    private static readonly HashSet<string> DenyModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "deny",
        "denied"
    };

    public PermissionEvaluator(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AccessDecision> EvaluateAsync(Guid tenantId, Guid userId, string permissionCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
        {
            return new AccessDecision(false, "deny", Reason: "Permissão inválida.");
        }

        var permission = await _dbContext.Permissions
            .AsNoTracking()
            .Where(p => p.Code == permissionCode)
            .Select(p => new { p.Id })
            .FirstOrDefaultAsync(cancellationToken);

        if (permission is null)
        {
            return new AccessDecision(false, "deny", Reason: "Permissão não cadastrada.");
        }

        var overrideRule = await _dbContext.UserPermissionOverrides
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.PermissionId == permission.Id)
            .Select(x => new { x.AccessMode, x.LimitValue, x.LimitPayload })
            .FirstOrDefaultAsync(cancellationToken);

        if (overrideRule is not null)
        {
            return NormalizeDecision(overrideRule.AccessMode, overrideRule.LimitValue, overrideRule.LimitPayload, "Override do usuário");
        }

        var profileIds = await _dbContext.UserProfiles
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId)
            .Select(x => x.ProfileId)
            .ToListAsync(cancellationToken);

        if (profileIds.Count == 0)
        {
            return new AccessDecision(false, "deny", Reason: "Usuário sem grupo/perfil vinculado.");
        }

        var rules = await _dbContext.ProfilePermissions
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && profileIds.Contains(x.ProfileId) && x.PermissionId == permission.Id)
            .Select(x => new { x.AccessMode, x.LimitValue, x.LimitPayload })
            .ToListAsync(cancellationToken);

        if (rules.Count == 0)
        {
            return new AccessDecision(false, "deny", Reason: "Sem regra para esta permissão.");
        }

        if (rules.Any(r => DenyModes.Contains(r.AccessMode ?? "")))
        {
            return new AccessDecision(false, "deny", Reason: "Negado pelo grupo/perfil.");
        }

        var approvalRule = rules.FirstOrDefault(r => string.Equals(r.AccessMode, "approval_required", StringComparison.OrdinalIgnoreCase));
        if (approvalRule is not null)
        {
            return new AccessDecision(true, "approval_required", ApprovalRequired: true);
        }

        var limitedRule = rules.FirstOrDefault(r => string.Equals(r.AccessMode, "limited", StringComparison.OrdinalIgnoreCase));
        if (limitedRule is not null)
        {
            return new AccessDecision(true, "limited", limitedRule.LimitValue, limitedRule.LimitPayload);
        }

        var readOnlyRule = rules.FirstOrDefault(r => string.Equals(r.AccessMode, "read_only", StringComparison.OrdinalIgnoreCase));
        if (readOnlyRule is not null)
        {
            return new AccessDecision(true, "read_only");
        }

        if (rules.Any(r => string.Equals(r.AccessMode, "allow", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(r.AccessMode)))
        {
            return new AccessDecision(true, "allow");
        }

        return new AccessDecision(false, "deny", Reason: "Sem regra permitida para esta permissão.");
    }

    private static AccessDecision NormalizeDecision(string? accessMode, decimal? limitValue, string? limitPayload, string? reason)
    {
        var mode = string.IsNullOrWhiteSpace(accessMode) ? "deny" : accessMode.Trim().ToLowerInvariant();

        if (DenyModes.Contains(mode))
        {
            return new AccessDecision(false, "deny", Reason: reason ?? "Negado");
        }

        if (string.Equals(mode, "approval_required", StringComparison.OrdinalIgnoreCase))
        {
            return new AccessDecision(true, "approval_required", ApprovalRequired: true);
        }

        if (string.Equals(mode, "limited", StringComparison.OrdinalIgnoreCase))
        {
            return new AccessDecision(true, "limited", limitValue, limitPayload);
        }

        if (string.Equals(mode, "read_only", StringComparison.OrdinalIgnoreCase))
        {
            return new AccessDecision(true, "read_only");
        }

        if (string.Equals(mode, "allow", StringComparison.OrdinalIgnoreCase))
        {
            return new AccessDecision(true, "allow");
        }

        return new AccessDecision(false, "deny", Reason: reason ?? "Negado");
    }
}
