using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class CustomerTagRepository
{
    private readonly AppDbContext _dbContext;

    public CustomerTagRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CustomerTag?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerTags
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<CustomerTag>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerTags
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Order)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CustomerTag>> ListAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.CustomerTags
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
            .OrderBy(x => x.Order)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.CustomerTags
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
        return await _dbContext.CustomerTags
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerTags
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public void Add(CustomerTag tag)
    {
        _dbContext.CustomerTags.Add(tag);
    }

    public void Update(CustomerTag tag)
    {
        _dbContext.CustomerTags.Update(tag);
    }

    public void Delete(CustomerTag tag)
    {
        _dbContext.CustomerTags.Remove(tag);
    }
}
