using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class RefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<RefreshToken>> GetByTenantIdAsync(Guid tenantId, Guid? userId, CancellationToken cancellationToken)
    {
        var query = _dbContext.RefreshTokens
            .AsNoTracking()
            .Where(rt => rt.TenantId == tenantId && rt.RevokedAt == null);

        if (userId.HasValue)
        {
            query = query.Where(rt => rt.UserId == userId.Value);
        }

        return await query
            .OrderByDescending(rt => rt.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<RefreshToken?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Id == id && rt.TenantId == tenantId && rt.RevokedAt == null, cancellationToken);
    }

    public async Task RevokeAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        refreshToken.RevokedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
