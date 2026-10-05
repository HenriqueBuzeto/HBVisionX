using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class CustomerGroupRepository
{
    private readonly AppDbContext _dbContext;

    public CustomerGroupRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CustomerGroup?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerGroups
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<CustomerGroup>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerGroups
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CustomerGroup>> ListAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.CustomerGroups
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        }

        if (activeOnly.HasValue && activeOnly.Value)
        {
            query = query.Where(x => x.Active);
        }

        return await query
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.CustomerGroups
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        }

        if (activeOnly.HasValue && activeOnly.Value)
        {
            query = query.Where(x => x.Active);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerGroups
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.CustomerGroups
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public void Add(CustomerGroup customerGroup)
    {
        _dbContext.CustomerGroups.Add(customerGroup);
    }

    public void Update(CustomerGroup customerGroup)
    {
        _dbContext.CustomerGroups.Update(customerGroup);
    }

    public void Delete(CustomerGroup customerGroup)
    {
        _dbContext.CustomerGroups.Remove(customerGroup);
    }
}
