using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class FiscalCompanySettingsRepository
{
    private readonly AppDbContext _dbContext;

    public FiscalCompanySettingsRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FiscalCompanySettings?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Branch.TenantId == tenantId, cancellationToken);
    }

    public async Task UpdateAsync(FiscalCompanySettings settings, CancellationToken cancellationToken)
    {
        _dbContext.FiscalCompanySettings.Update(settings);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
