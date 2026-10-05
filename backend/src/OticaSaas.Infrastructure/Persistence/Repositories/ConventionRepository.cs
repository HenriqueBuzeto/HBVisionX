using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class ConventionRepository
{
    private readonly AppDbContext _dbContext;

    public ConventionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Convention?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<Convention>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Convention>> ListAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.Conventions
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || 
                                     (x.Code != null && x.Code.Contains(search)) ||
                                     (x.Description != null && x.Description.Contains(search)));
        }

        if (activeOnly.HasValue && activeOnly.Value)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.Conventions
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || 
                                     (x.Code != null && x.Code.Contains(search)) ||
                                     (x.Description != null && x.Description.Contains(search)));
        }

        if (activeOnly.HasValue && activeOnly.Value)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .AnyAsync(x => x.TenantId == tenantId && x.Code == code, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(Guid tenantId, string code, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.Conventions
            .AnyAsync(x => x.TenantId == tenantId && x.Code == code && x.Id != excludeId, cancellationToken);
    }

    public void Add(Convention convention)
    {
        _dbContext.Conventions.Add(convention);
    }

    public void Update(Convention convention)
    {
        _dbContext.Conventions.Update(convention);
    }

    public void Delete(Convention convention)
    {
        _dbContext.Conventions.Remove(convention);
    }
}
