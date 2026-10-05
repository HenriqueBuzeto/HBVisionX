using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class OriginRepository
{
    private readonly AppDbContext _dbContext;

    public OriginRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Origin?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Origins
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<Origin>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Origins
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Origin>> ListAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.Origins
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || (x.Description != null && x.Description.Contains(search)));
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
        var query = _dbContext.Origins
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        }

        if (activeOnly.HasValue && activeOnly.Value)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, CancellationToken cancellationToken)
    {
        return await _dbContext.Origins
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.Origins
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public void Add(Origin origin)
    {
        _dbContext.Origins.Add(origin);
    }

    public void Update(Origin origin)
    {
        _dbContext.Origins.Update(origin);
    }

    public void Delete(Origin origin)
    {
        _dbContext.Origins.Remove(origin);
    }
}
