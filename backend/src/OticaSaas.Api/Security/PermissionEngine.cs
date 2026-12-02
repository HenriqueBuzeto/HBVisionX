using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public enum EnforcementMode
{
    Disabled,
    Shadow,
    Enforced
}

public sealed record AccessDecisionResult(
    bool Allowed,
    string Mode,
    string? Reason = null,
    string? PermissionKey = null,
    string? Source = null,
    Guid? ProfileId = null,
    Guid? OverrideId = null,
    string? PolicyKey = null,
    decimal? LimitValue = null,
    string? LimitPayload = null,
    bool ApprovalRequired = false,
    bool ShadowModeWouldDeny = false
);

internal sealed record RawEvaluation(
    bool Allowed,
    string Mode,
    string? Reason = null,
    string? PermissionKey = null,
    string? Source = null,
    Guid? ProfileId = null,
    Guid? OverrideId = null,
    string? PolicyKey = null,
    decimal? LimitValue = null,
    string? LimitPayload = null,
    bool ApprovalRequired = false
);

public interface IPermissionEngine
{
    Task<AccessDecisionResult> EvaluateAsync(Guid tenantId, Guid userId, string permissionCode, EnforcementMode mode, CancellationToken cancellationToken = default);
    Task InvalidateUserCacheAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default);
    Task InvalidateProfileCacheAsync(Guid tenantId, Guid profileId, CancellationToken cancellationToken = default);
}

public sealed class PermissionEngine : IPermissionEngine
{
    private readonly AppDbContext _dbContext;
    private readonly IMemoryCache _cache;
    private readonly ILogger<PermissionEngine> _logger;

    public PermissionEngine(AppDbContext dbContext, IMemoryCache cache, ILogger<PermissionEngine> logger)
    {
        _dbContext = dbContext;
        _cache = cache;
        _logger = logger;
    }

    public async Task<AccessDecisionResult> EvaluateAsync(Guid tenantId, Guid userId, string permissionCode, EnforcementMode mode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
        {
            return ApplyEnforcement(new RawEvaluation(false, "deny", "Permissão inválida.", permissionCode, "InvalidCode"), mode);
        }

        // 1. Validar Usuário e Tenant Diretor
        var user = await _dbContext.Users
            .Where(u => u.Id == userId && u.TenantId == tenantId && u.DeletedAt == null)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null || user.IsLocked || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyEnforcement(new RawEvaluation(false, "deny", "Usuário inativo ou não pertence ao tenant.", permissionCode, "InactiveOrInvalidUser"), mode);
        }

        // 2. Tenant Director -> ALLOW ALL dentro do Tenant (NÃO bypassa Tenant Isolation)
        if (user.IsTenantDirector)
        {
            return new AccessDecisionResult(true, "allow", "Acesso concedido por Diretor do Tenant.", permissionCode, Source: "TenantDirector");
        }

        // 3. Obter metadados da Permissão
        var permission = await _dbContext.Permissions
            .AsNoTracking()
            .Where(p => p.Code == permissionCode && p.IsActive)
            .Select(p => new { p.Id, p.Code, p.PolicyKey })
            .FirstOrDefaultAsync(cancellationToken);

        if (permission == null)
        {
            return ApplyEnforcement(new RawEvaluation(false, "deny", "Permissão inexistente ou inativa.", permissionCode, "InactiveOrMissingPermission"), mode);
        }

        // 4. Obter Grupos e GroupRevisions associados para chave de cache composta
        var userProfiles = await _dbContext.UserProfiles
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId)
            .Select(x => new { x.ProfileId, x.Profile.GroupRevision })
            .ToListAsync(cancellationToken);

        var groupRevisionHash = string.Join(";", userProfiles.OrderBy(p => p.ProfileId).Select(p => $"{p.ProfileId:N}:{p.GroupRevision}"));
        var cacheKey = $"perm_engine:{tenantId}:{userId}:{user.AuthRevision}:{groupRevisionHash}:{permissionCode}";

        if (!_cache.TryGetValue<RawEvaluation>(cacheKey, out var raw) || raw == null)
        {
            var profileIds = userProfiles.Select(p => p.ProfileId).ToList();
            raw = await ComputeRawEvaluationAsync(tenantId, userId, permission.Id, permissionCode, profileIds, cancellationToken);
            _cache.Set(cacheKey, raw, TimeSpan.FromMinutes(5));
        }

        return ApplyEnforcement(raw, mode);
    }

    private async Task<RawEvaluation> ComputeRawEvaluationAsync(Guid tenantId, Guid userId, Guid permissionId, string permissionCode, List<Guid> profileIds, CancellationToken cancellationToken)
    {
        // 5. Avaliar User Overrides (Precedência Máxima: User DENY > User ALLOW)
        var userOverride = await _dbContext.UserPermissionOverrides
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.PermissionId == permissionId)
            .Select(x => new { x.AccessMode, x.LimitValue, x.LimitPayload, x.Reason })
            .FirstOrDefaultAsync(cancellationToken);

        if (userOverride != null)
        {
            var isAllow = string.Equals(userOverride.AccessMode, "allow", StringComparison.OrdinalIgnoreCase);
            return isAllow
                ? new RawEvaluation(true, "allow", userOverride.Reason ?? "Override individual permitido", permissionCode, Source: "UserOverrideALLOW", LimitValue: userOverride.LimitValue, LimitPayload: userOverride.LimitPayload)
                : new RawEvaluation(false, "deny", userOverride.Reason ?? "Override individual bloqueado", permissionCode, Source: "UserOverrideDENY");
        }

        // 6. Avaliar Grupos Associados (Group ALLOW)
        if (profileIds.Count > 0)
        {
            var groupPermissions = await _dbContext.ProfilePermissions
                .AsNoTracking()
                .Include(pp => pp.Profile)
                .Where(pp => pp.TenantId == tenantId && profileIds.Contains(pp.ProfileId) && pp.PermissionId == permissionId)
                .ToListAsync(cancellationToken);

            var allowRule = groupPermissions.FirstOrDefault(pp => string.Equals(pp.AccessMode, "allow", StringComparison.OrdinalIgnoreCase));
            if (allowRule != null)
            {
                return new RawEvaluation(true, "allow", $"Concedido pelo Grupo: {allowRule.Profile?.Name}", permissionCode, Source: "GroupALLOW", ProfileId: allowRule.ProfileId, LimitValue: allowRule.LimitValue, LimitPayload: allowRule.LimitPayload);
            }
        }

        // 7. Nenhuma regra encontrada -> Default DENY
        return new RawEvaluation(false, "deny", "Sem permissão concedida por grupo ou override.", permissionCode, Source: "DefaultDENY");
    }

    private static AccessDecisionResult ApplyEnforcement(RawEvaluation raw, EnforcementMode enforcementMode)
    {
        if (raw.Allowed)
        {
            return new AccessDecisionResult(true, raw.Mode, raw.Reason, raw.PermissionKey, raw.Source, raw.ProfileId, raw.OverrideId, raw.PolicyKey, raw.LimitValue, raw.LimitPayload, raw.ApprovalRequired);
        }

        if (enforcementMode == EnforcementMode.Shadow)
        {
            // Em Shadow Mode a execução é liberada mas o resultado sinaliza WOULD_DENY
            return new AccessDecisionResult(true, "shadow_allowed", raw.Reason, raw.PermissionKey, raw.Source, raw.ProfileId, raw.OverrideId, raw.PolicyKey, raw.LimitValue, raw.LimitPayload, raw.ApprovalRequired, ShadowModeWouldDeny: true);
        }

        return new AccessDecisionResult(false, raw.Mode, raw.Reason, raw.PermissionKey, raw.Source, raw.ProfileId, raw.OverrideId, raw.PolicyKey, raw.LimitValue, raw.LimitPayload, raw.ApprovalRequired);
    }

    public async Task InvalidateUserCacheAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId, cancellationToken);
        if (user != null)
        {
            user.AuthRevision++;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("[PermissionEngine] User cache invalidated for Tenant {TenantId}, User {UserId}", tenantId, userId);
    }

    public async Task InvalidateProfileCacheAsync(Guid tenantId, Guid profileId, CancellationToken cancellationToken = default)
    {
        // O(1) Invalidation: Atualiza apenas o GroupRevision do Profile.
        // A chave de cache do usuário é composta pelo hash de GroupRevisions dos seus perfis,
        // invalidando automaticamente o cache de todos os membros sem N updates em users!
        var profile = await _dbContext.Profiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == profileId, cancellationToken);
        if (profile != null)
        {
            profile.GroupRevision++;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("[PermissionEngine] GroupRevision incremented for Profile {ProfileId}, dynamically invalidating all members in O(1)", profileId);
    }
}
