using System;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security.Scopes;

public enum DataScopeType
{
    Own,
    Branch,
    MultiBranch,
    Tenant
}

public interface IDataScopeResolver<TResource> where TResource : TenantEntity
{
    Task<Expression<Func<TResource, bool>>> BuildScopeFilterAsync(
        Guid tenantId,
        Guid userId,
        Guid? currentBranchId,
        DataScopeType requestedScope,
        CancellationToken cancellationToken = default);
}

public interface IBranchAccessService
{
    Task<bool> IsBranchAllowedAsync(Guid tenantId, Guid userId, Guid branchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetAllowedBranchIdsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default);
    Task GrantBranchAccessAsync(Guid tenantId, Guid userId, Guid branchId, Guid grantedByUserId, CancellationToken cancellationToken = default);
    Task RevokeBranchAccessAsync(Guid tenantId, Guid userId, Guid branchId, CancellationToken cancellationToken = default);
}

public sealed class BranchAccessService : IBranchAccessService
{
    private readonly AppDbContext _db;

    public BranchAccessService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsBranchAllowedAsync(Guid tenantId, Guid userId, Guid branchId, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty) return false;
        return (await GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken)).Contains(branchId);
    }

    public async Task<IReadOnlyList<Guid>> GetAllowedBranchIdsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null || user.IsLocked || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase)) return Array.Empty<Guid>();

        var hasGlobal = await _db.UserScopes.AsNoTracking().AnyAsync(s => s.TenantId == tenantId && s.UserId == userId && s.DeletedAt == null && s.Status == "active" && s.ScopeType == "global" && (s.ScopeKey == "all" || s.ScopeKey == "*"), cancellationToken);
        if (user.IsTenantDirector || hasGlobal)
        {
            return await _db.Branches
                .AsNoTracking()
                .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
        }

        var branchIds = new HashSet<Guid>();
        if (user.PrimaryBranchId.HasValue)
        {
            branchIds.Add(user.PrimaryBranchId.Value);
        }

        var explicitIds = await _db.UserBranchAccesses
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.UserId == userId)
            .Select(a => a.BranchId)
            .ToListAsync(cancellationToken);

        foreach (var id in explicitIds) branchIds.Add(id);

        var scopeKeys = await _db.UserScopes.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.UserId == userId && s.DeletedAt == null && s.Status == "active" && s.ScopeType == "branch")
            .Select(s => s.ScopeKey).ToListAsync(cancellationToken);
        foreach (var key in scopeKeys)
            if (Guid.TryParse(key, out var id)) branchIds.Add(id);

        return await _db.Branches.AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null && branchIds.Contains(b.Id))
            .Select(b => b.Id).ToListAsync(cancellationToken);
    }

    public async Task GrantBranchAccessAsync(Guid tenantId, Guid userId, Guid branchId, Guid grantedByUserId, CancellationToken cancellationToken = default)
    {
        var branchExists = await _db.Branches.AnyAsync(b => b.TenantId == tenantId && b.Id == branchId && b.DeletedAt == null, cancellationToken);
        if (!branchExists) throw new InvalidOperationException("Filial inexistente ou de outro tenant.");

        if (!await _db.Users.AnyAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken))
            throw new InvalidOperationException("Usuário inexistente ou de outro tenant.");

        var existing = await _db.UserBranchAccesses
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.UserId == userId && a.BranchId == branchId, cancellationToken);

        if (existing == null)
        {
            _db.UserBranchAccesses.Add(new UserBranchAccess
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                BranchId = branchId,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = grantedByUserId
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RevokeBranchAccessAsync(Guid tenantId, Guid userId, Guid branchId, CancellationToken cancellationToken = default)
    {
        var existing = await _db.UserBranchAccesses
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.UserId == userId && a.BranchId == branchId, cancellationToken);

        if (existing != null)
        {
            _db.UserBranchAccesses.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
