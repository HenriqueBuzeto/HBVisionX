using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class FiscalProviderSettingsRepository
{
    private readonly AppDbContext _dbContext;

    public FiscalProviderSettingsRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FiscalProviderSettings?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.FiscalProviderSettings
            .AsNoTracking()
            .Include(fps => fps.Branch)
            .FirstOrDefaultAsync(fps => fps.Branch.TenantId == tenantId, cancellationToken);
    }

    public async Task UpdateAsync(FiscalProviderSettings settings, CancellationToken cancellationToken)
    {
        _dbContext.FiscalProviderSettings.Update(settings);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
