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
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null || user.Status != "active") return false;

        // Tenant Director tem acesso total a todas as filiais do seu tenant
        if (user.IsTenantDirector)
        {
            var branchExists = await _db.Branches
                .AsNoTracking()
                .AnyAsync(b => b.TenantId == tenantId && b.Id == branchId && b.DeletedAt == null, cancellationToken);
            return branchExists;
        }

        // Filial primária
        if (user.PrimaryBranchId == branchId) return true;

        // Vínculos explícitos em UserBranchAccess
        var hasExplicitAccess = await _db.UserBranchAccesses
            .AsNoTracking()
            .AnyAsync(a => a.TenantId == tenantId && a.UserId == userId && a.BranchId == branchId, cancellationToken);

        if (hasExplicitAccess) return true;

        // Fallback para UserScope
        return await _db.UserScopes
            .AsNoTracking()
            .AnyAsync(s => s.TenantId == tenantId && s.UserId == userId && s.ScopeType == "branch" && s.ScopeKey == branchId.ToString() && s.Status == "active", cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetAllowedBranchIdsAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null || user.Status != "active") return Array.Empty<Guid>();

        if (user.IsTenantDirector)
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

        return branchIds.ToList();
    }

    public async Task GrantBranchAccessAsync(Guid tenantId, Guid userId, Guid branchId, Guid grantedByUserId, CancellationToken cancellationToken = default)
    {
        var branchExists = await _db.Branches.AnyAsync(b => b.TenantId == tenantId && b.Id == branchId && b.DeletedAt == null, cancellationToken);
        if (!branchExists) throw new InvalidOperationException("Filial inexistente ou de outro tenant.");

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
