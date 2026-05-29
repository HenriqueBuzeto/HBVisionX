using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public class PermissionService : IPermissionService
{
    private readonly AppDbContext _context;
    private readonly AuditLogService _auditLogService;

    public PermissionService(AppDbContext context, AuditLogService auditLogService)
    {
        _context = context;
        _auditLogService = auditLogService;
    }

    /// <summary>
    /// Verifica se o perfil é Admin ("Admin" ou "Admin Master").
    /// </summary>
    private static bool IsAdminProfile(Profile profile)
    {
        return profile != null &&
               (string.Equals(profile.Name, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(profile.Name, "Admin Master", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> HasPermissionAsync(Guid userId, Guid tenantId, string module, string? resource, string action)
    {
        // 1. Validar usuário ativo e não deletado
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);

        if (user == null || user.DeletedAt != null || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // 2. Buscar perfis do usuário (com permissões e permissões do catálogo)
        var userProfiles = await _context.UserProfiles
            .AsNoTracking()
            .Include(up => up.Profile)
                .ThenInclude(p => p.ProfilePermissions)
                .ThenInclude(pp => pp.Permission)
            .Where(up => up.UserId == userId && up.TenantId == tenantId)
            .ToListAsync();

        // 3. Admin bypass: se qualquer perfil for Admin, permite tudo
        foreach (var up in userProfiles)
        {
            if (up.Profile != null && IsAdminProfile(up.Profile))
            {
                return true;
            }
        }

        // 4. Perfis ativos apenas
        var activeProfiles = userProfiles
            .Where(up => up.Profile != null && string.Equals(up.Profile.Status, "active", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // 5. Coletar todas as permissões dos perfis ativos
        var profilePermissions = activeProfiles
            .SelectMany(up => up.Profile!.ProfilePermissions)
            .Where(pp => string.Equals(pp.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // 6. Coletar overrides do usuário
        var overrides = await _context.UserPermissionOverrides
            .AsNoTracking()
            .Include(upo => upo.Permission)
            .Where(upo => upo.UserId == userId && upo.TenantId == tenantId)
            .ToListAsync();

        var deniedOverrides = overrides
            .Where(o => string.Equals(o.AccessMode, "deny", StringComparison.OrdinalIgnoreCase))
            .Select(o => o.Permission)
            .ToList();

        var grantedOverrides = overrides
            .Where(o => string.Equals(o.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
            .Select(o => o.Permission)
            .ToList();

        // 7. Construir lista efetiva: perfis + grants - denies
        var effectivePermissions = profilePermissions
            .Select(pp => pp.Permission)
            .Concat(grantedOverrides)
            .Except(deniedOverrides, new PermissionComparer())
            .ToList();

        // 8. Verificar se a permissão solicitada está na lista efetiva
        return effectivePermissions.Any(p =>
            string.Equals(p.Module, module, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Action, action, StringComparison.OrdinalIgnoreCase) &&
            (resource == null || string.IsNullOrEmpty(resource) ||
             string.Equals(p.Resource, resource, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(p.Resource, module, StringComparison.OrdinalIgnoreCase) ||
             string.IsNullOrEmpty(p.Resource)));
    }

    public async Task<Dictionary<string, bool>> GetUserPermissionsAsync(Guid userId, Guid tenantId)
    {
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // 1. Validar usuário ativo e não deletado
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);

        if (user == null || user.DeletedAt != null || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            return result;
        }

        // 2. Buscar perfis do usuário
        var userProfiles = await _context.UserProfiles
            .AsNoTracking()
            .Include(up => up.Profile)
                .ThenInclude(p => p.ProfilePermissions)
                .ThenInclude(pp => pp.Permission)
            .Where(up => up.UserId == userId && up.TenantId == tenantId)
            .ToListAsync();

        // 3. Admin bypass: retornar TODAS as permissões ativas do catálogo
        foreach (var up in userProfiles)
        {
            if (up.Profile != null && IsAdminProfile(up.Profile))
            {
                var allPermissions = await _context.Permissions
                    .AsNoTracking()
                    .Where(p => !string.IsNullOrEmpty(p.Code))
                    .ToListAsync();

                foreach (var perm in allPermissions)
                {
                    result[perm.Code] = true;
                }

                return result;
            }
        }

        // 4. Perfis ativos apenas
        var activeProfiles = userProfiles
            .Where(up => up.Profile != null && string.Equals(up.Profile.Status, "active", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // 5. Permissões dos perfis ativos
        var profilePermissions = activeProfiles
            .SelectMany(up => up.Profile!.ProfilePermissions)
            .Where(pp => string.Equals(pp.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
            .Select(pp => pp.Permission)
            .ToList();

        foreach (var perm in profilePermissions)
        {
            var key = PermissionCode(perm);
            if (!string.IsNullOrEmpty(key))
            {
                result[key] = true;
            }
        }

        // 6. Aplicar overrides
        var overrides = await _context.UserPermissionOverrides
            .AsNoTracking()
            .Include(upo => upo.Permission)
            .Where(upo => upo.UserId == userId && upo.TenantId == tenantId)
            .ToListAsync();

        foreach (var over in overrides)
        {
            var key = PermissionCode(over.Permission);
            if (string.IsNullOrEmpty(key)) continue;

            if (string.Equals(over.AccessMode, "allow", StringComparison.OrdinalIgnoreCase))
            {
                result[key] = true; // grant adiciona
            }
            else if (string.Equals(over.AccessMode, "deny", StringComparison.OrdinalIgnoreCase))
            {
                result[key] = false; // deny remove
            }
        }

        // 7. Remover entradas false (denies) - retornar apenas permissões efetivas
        var effective = result
            .Where(kv => kv.Value)
            .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

        return effective;
    }

    /// <summary>
    /// Retorna o código da permissão no formato module.action (sempre, ignorando resource).
    /// </summary>
    private static string PermissionCode(Permission perm)
    {
        if (perm == null) return string.Empty;
        if (!string.IsNullOrEmpty(perm.Code)) return perm.Code;
        if (string.IsNullOrEmpty(perm.Module) || string.IsNullOrEmpty(perm.Action)) return string.Empty;
        return $"{perm.Module}.{perm.Action}";
    }

    /// <summary>
    /// Compara permissões pelo código para usar em Except.
    /// </summary>
    private class PermissionComparer : IEqualityComparer<Permission>
    {
        public bool Equals(Permission? x, Permission? y)
        {
            if (x == null && y == null) return true;
            if (x == null || y == null) return false;
            return string.Equals(PermissionCode(x), PermissionCode(y), StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(Permission obj)
        {
            return PermissionCode(obj).ToLowerInvariant().GetHashCode();
        }
    }

    public async Task SetUserPermissionOverrideAsync(Guid userId, Guid tenantId, Guid permissionId, bool granted, Guid grantedBy, string? reason)
    {
        // Validar: admin não pode remover permissão de si mesmo
        if (userId == grantedBy && !granted)
        {
            throw new UnauthorizedAccessException("Um administrador não pode remover permissões de si mesmo.");
        }

        var existingOverride = await _context.UserPermissionOverrides
            .FirstOrDefaultAsync(upo =>
                upo.UserId == userId &&
                upo.TenantId == tenantId &&
                upo.PermissionId == permissionId);

        var beforeState = existingOverride != null ? new { AccessMode = existingOverride.AccessMode, Reason = existingOverride.Reason } : null;

        if (existingOverride != null)
        {
            existingOverride.AccessMode = granted ? "allow" : "deny";
            existingOverride.Reason = reason;
            existingOverride.UpdatedAt = DateTimeOffset.UtcNow;
            existingOverride.UpdatedBy = grantedBy;
        }
        else
        {
            var userPermissionOverride = new UserPermissionOverride
            {
                TenantId = tenantId,
                UserId = userId,
                PermissionId = permissionId,
                AccessMode = granted ? "allow" : "deny",
                Reason = reason,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = grantedBy,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = grantedBy
            };

            _context.UserPermissionOverrides.Add(userPermissionOverride);
        }

        await _context.SaveChangesAsync();

        // Log de auditoria
        var afterState = new { AccessMode = granted ? "allow" : "deny", Reason = reason };
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: existingOverride != null ? "permission_override.updated" : "permission_override.created",
            entityType: "UserPermissionOverride",
            entityId: userId,
            actorUserId: grantedBy,
            before: beforeState,
            after: afterState,
            metadata: new Dictionary<string, object?>
            {
                { "targetUserId", userId },
                { "permissionId", permissionId },
                { "granted", granted }
            }
        );
    }
}
