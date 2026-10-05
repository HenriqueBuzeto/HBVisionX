using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public interface IManagementCeilingGuard
{
    Task<(bool Allowed, string? ErrorReason)> CanManageTargetUserAsync(Guid tenantId, Guid actorUserId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<(bool Allowed, string? ErrorReason)> CanGrantPermissionsAsync(Guid tenantId, Guid actorUserId, IEnumerable<string> permissionCodes, CancellationToken cancellationToken = default);
    Task<(bool Allowed, string? ErrorReason)> CanDemoteDirectorAsync(Guid tenantId, Guid actorUserId, Guid targetDirectorId, CancellationToken cancellationToken = default);
    Task<(bool Allowed, string? ErrorReason)> CanAssignProfileAsync(Guid tenantId, Guid actorUserId, Guid profileId, CancellationToken cancellationToken = default);
}

public sealed class ManagementCeilingGuard : IManagementCeilingGuard
{
    private readonly AppDbContext _db;

    public ManagementCeilingGuard(AppDbContext db)
    {
        _db = db;
    }

    private Task<bool> EnsureDirectorStatusAsync(User actor, Guid tenantId, Guid actorUserId, CancellationToken cancellationToken)
    {
        return Task.FromResult(actor.IsTenantDirector);
    }

    public async Task<(bool Allowed, string? ErrorReason)> CanManageTargetUserAsync(Guid tenantId, Guid actorUserId, Guid targetUserId, CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == actorUserId && u.DeletedAt == null, cancellationToken);

        if (actor == null) return (false, "Operador não encontrado.");

        if (await EnsureDirectorStatusAsync(actor, tenantId, actorUserId, cancellationToken)) return (true, null);

        var target = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == targetUserId && u.DeletedAt == null, cancellationToken);

        if (target == null) return (false, "Usuário destino não encontrado.");

        // Um não-diretor nunca pode alterar um Diretor
        if (target.IsTenantDirector)
        {
            return (false, "Operador não possui autoridade para gerenciar um Diretor do Tenant.");
        }

        return (true, null);
    }

    public async Task<(bool Allowed, string? ErrorReason)> CanGrantPermissionsAsync(Guid tenantId, Guid actorUserId, IEnumerable<string> permissionCodes, CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == actorUserId && u.DeletedAt == null, cancellationToken);

        if (actor == null) return (false, "Operador não encontrado.");

        // Diretor do Tenant tem teto máximo absoluto de concessão dentro do tenant
        if (await EnsureDirectorStatusAsync(actor, tenantId, actorUserId, cancellationToken)) return (true, null);

        // Distinção CanUse vs CanGrant:
        // Para delegar, o ator precisa ter expressamente a permissão administrativa de gestão de acessos (admin.permissions.manage)
        var actorProfileIds = await _db.UserProfiles
            .Where(up => up.TenantId == tenantId && up.UserId == actorUserId)
            .Select(up => up.ProfileId)
            .ToListAsync(cancellationToken);

        var actorGrantedPermCodes = await _db.ProfilePermissions
            .Include(pp => pp.Permission)
            .Where(pp => pp.TenantId == tenantId && actorProfileIds.Contains(pp.ProfileId) && pp.AccessMode == "allow")
            .Select(pp => pp.Permission.Code)
            .ToListAsync(cancellationToken);

        var actorAllowedSet = actorGrantedPermCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!actorAllowedSet.Contains(Permissions.Admin.PermissionsManage))
        {
            return (false, "Distinção CanUse vs CanGrant: O operador possui capacidade operacional mas NÃO possui permissão administrativa para delegar permissões.");
        }

        foreach (var code in permissionCodes)
        {
            if (!actorAllowedSet.Contains(code))
            {
                return (false, $"Management Ceiling: O operador não pode conceder a permissão '{code}' porque ela excede o teto de privilégios que ele próprio possui.");
            }
        }

        return (true, null);
    }

    public async Task<(bool Allowed, string? ErrorReason)> CanDemoteDirectorAsync(Guid tenantId, Guid actorUserId, Guid targetDirectorId, CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == actorUserId && u.DeletedAt == null, cancellationToken);

        if (actor == null) return (false, "Operador não encontrado.");

        await EnsureDirectorStatusAsync(actor, tenantId, actorUserId, cancellationToken);

        if (!actor.IsTenantDirector)
        {
            return (false, "Apenas um Diretor pode alterar outro Diretor.");
        }

        if (actorUserId == targetDirectorId)
        {
            return (false, "Operador não pode remover o próprio status de Diretor.");
        }

        // Concurrency Guard: Contagem atômica de diretores ativos do tenant
        var activeDirectorsCount = await _db.Users
            .CountAsync(u => u.TenantId == tenantId && u.IsTenantDirector && u.Status == "active" && u.DeletedAt == null, cancellationToken);

        if (activeDirectorsCount <= 1)
        {
            return (false, "Operação bloqueada: o Tenant não pode ficar sem nenhum Diretor ativo.");
        }

        return (true, null);
    }

    public async Task<(bool Allowed, string? ErrorReason)> CanAssignProfileAsync(Guid tenantId, Guid actorUserId, Guid profileId, CancellationToken cancellationToken = default)
    {
        var actor = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == actorUserId && u.DeletedAt == null, cancellationToken);

        if (actor == null) return (false, "Operador não encontrado.");
        if (await EnsureDirectorStatusAsync(actor, tenantId, actorUserId, cancellationToken)) return (true, null);

        var targetProfile = await _db.Profiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == profileId, cancellationToken);

        if (targetProfile == null) return (false, "Perfil não encontrado.");

        var actorMaxHierarchy = await _db.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.TenantId == tenantId && up.UserId == actorUserId)
            .MaxAsync(up => (int?)up.Profile.HierarchyLevel, cancellationToken) ?? 0;

        if (targetProfile.HierarchyLevel > actorMaxHierarchy)
        {
            return (false, $"Management Ceiling: Operador (nível {actorMaxHierarchy}) não pode atribuir um perfil com nível de hierarquia superior ({targetProfile.HierarchyLevel}).");
        }

        return (true, null);
    }
}
