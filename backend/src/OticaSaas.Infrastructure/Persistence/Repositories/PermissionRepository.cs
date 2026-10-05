using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class PermissionRepository
{
    private readonly AppDbContext _dbContext;

    public PermissionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetUserAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<UserProfile>> GetUserProfilesAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.UserProfiles
            .AsNoTracking()
            .Include(up => up.Profile)
                .ThenInclude(p => p.ProfilePermissions)
                .ThenInclude(pp => pp.Permission)
            .Where(up => up.UserId == userId && up.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Permission>> GetAllPermissionsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Permissions
            .AsNoTracking()
            .Where(p => !string.IsNullOrEmpty(p.Code))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<UserPermissionOverride>> GetUserPermissionOverridesAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.UserPermissionOverrides
            .AsNoTracking()
            .Include(upo => upo.Permission)
            .Where(upo => upo.UserId == userId && upo.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserPermissionOverride?> GetUserPermissionOverrideAsync(Guid userId, Guid tenantId, Guid permissionId, CancellationToken cancellationToken)
    {
        return await _dbContext.UserPermissionOverrides
            .FirstOrDefaultAsync(upo =>
                upo.UserId == userId &&
                upo.TenantId == tenantId &&
                upo.PermissionId == permissionId,
                cancellationToken);
    }

    public async Task CreateUserPermissionOverrideAsync(UserPermissionOverride overrideRecord, CancellationToken cancellationToken)
    {
        _dbContext.UserPermissionOverrides.Add(overrideRecord);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateUserPermissionOverrideAsync(UserPermissionOverride overrideRecord, CancellationToken cancellationToken)
    {
        _dbContext.UserPermissionOverrides.Update(overrideRecord);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
