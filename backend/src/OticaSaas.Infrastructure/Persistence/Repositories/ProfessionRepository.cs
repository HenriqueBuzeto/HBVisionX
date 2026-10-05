using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class ProfessionRepository
{
    private readonly AppDbContext _dbContext;

    public ProfessionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Profession?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Professions
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken);
    }

    public async Task<List<Profession>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Professions
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Profession>> ListAsync(Guid tenantId, string? search, bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _dbContext.Professions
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
        var query = _dbContext.Professions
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
        return await _dbContext.Professions
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(Guid tenantId, string name, Guid excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.Professions
            .AnyAsync(x => x.TenantId == tenantId && x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public void Add(Profession profession)
    {
        _dbContext.Professions.Add(profession);
    }

    public void Update(Profession profession)
    {
        _dbContext.Professions.Update(profession);
    }

    public void Delete(Profession profession)
    {
        _dbContext.Professions.Remove(profession);
    }
}
