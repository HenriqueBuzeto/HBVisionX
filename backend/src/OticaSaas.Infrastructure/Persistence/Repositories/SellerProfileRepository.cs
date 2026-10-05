using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class SellerProfileRepository
{
    private readonly AppDbContext _dbContext;

    public SellerProfileRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<SellerProfile>> GetByTenantIdAsync(Guid tenantId, string? q, CancellationToken cancellationToken)
    {
        var query = _dbContext.SellerProfiles
            .Include(sp => sp.User)
            .Where(sp => sp.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var searchTerm = q.Trim().ToLower();
            query = query.Where(sp =>
                sp.User != null && (
                    sp.User.Name.ToLower().Contains(searchTerm) ||
                    sp.User.Email.ToLower().Contains(searchTerm)));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<SellerProfile?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SellerProfiles
            .Include(sp => sp.User)
            .FirstOrDefaultAsync(sp => sp.Id == id && sp.TenantId == tenantId, cancellationToken);
    }

    public async Task<bool> ExistsByUserIdAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.SellerProfiles
            .AnyAsync(sp => sp.TenantId == tenantId && sp.UserId == userId, cancellationToken);
    }

    public async Task AddAsync(SellerProfile sellerProfile, CancellationToken cancellationToken)
    {
        _dbContext.SellerProfiles.Add(sellerProfile);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SellerProfile sellerProfile, CancellationToken cancellationToken)
    {
        _dbContext.SellerProfiles.Update(sellerProfile);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(SellerProfile sellerProfile, CancellationToken cancellationToken)
    {
        _dbContext.SellerProfiles.Remove(sellerProfile);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
