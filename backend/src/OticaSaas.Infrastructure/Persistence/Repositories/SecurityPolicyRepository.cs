using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class SecurityPolicyRepository
{
    private readonly AppDbContext _dbContext;

    public SecurityPolicyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SecurityPolicy?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SecurityPolicies
            .FirstOrDefaultAsync(sp => sp.TenantId == tenantId, cancellationToken);
    }

    public async Task AddAsync(SecurityPolicy securityPolicy, CancellationToken cancellationToken)
    {
        _dbContext.SecurityPolicies.Add(securityPolicy);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SecurityPolicy securityPolicy, CancellationToken cancellationToken)
    {
        _dbContext.SecurityPolicies.Update(securityPolicy);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(SecurityPolicy securityPolicy, CancellationToken cancellationToken)
    {
        _dbContext.SecurityPolicies.Remove(securityPolicy);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
