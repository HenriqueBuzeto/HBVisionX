using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class StockRepository
{
    private readonly AppDbContext _dbContext;

    public StockRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockBalance?> GetBalanceAsync(Guid branchId, Guid productId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.StockBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(sb => sb.BranchId == branchId && sb.ProductId == productId && sb.TenantId == tenantId && sb.DeletedAt == null, cancellationToken);
    }

    public async Task<List<StockBalance>> ListBalancesAsync(Guid tenantId, Guid? branchId, Guid? productId, string? searchQuery, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockBalances
            .Include(sb => sb.Product)
                .ThenInclude(p => p.Barcodes)
            .Include(sb => sb.Branch)
            .AsNoTracking()
            .Where(sb => sb.TenantId == tenantId && sb.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(sb => sb.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sb => sb.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var searchTerm = searchQuery.ToLower();
            query = query.Where(sb => 
                (sb.Product != null && (
                    sb.Product.Name.ToLower().Contains(searchTerm) ||
                    (sb.Product.Sku != null && sb.Product.Sku.ToLower().Contains(searchTerm)) ||
                    sb.Product.Barcodes.Any(b => b.Barcode.ToLower().Contains(searchTerm))
                ))
            );
        }

        return await query
            .OrderByDescending(sb => sb.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountBalancesAsync(Guid tenantId, Guid? branchId, Guid? productId, string? searchQuery, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockBalances
            .Include(sb => sb.Product)
                .ThenInclude(p => p.Barcodes)
            .AsNoTracking()
            .Where(sb => sb.TenantId == tenantId && sb.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(sb => sb.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sb => sb.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var searchTerm = searchQuery.ToLower();
            query = query.Where(sb => 
                (sb.Product != null && (
                    sb.Product.Name.ToLower().Contains(searchTerm) ||
                    (sb.Product.Sku != null && sb.Product.Sku.ToLower().Contains(searchTerm)) ||
                    sb.Product.Barcodes.Any(b => b.Barcode.ToLower().Contains(searchTerm))
                ))
            );
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<List<StockMovement>> ListMovementsAsync(Guid tenantId, Guid? branchId, Guid? productId, string? movementType, DateTimeOffset? startDate, DateTimeOffset? endDate, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Where(sm => sm.TenantId == tenantId && sm.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(sm => sm.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            query = query.Where(sm => sm.MovementType == movementType);
        }

        if (startDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt <= endDate.Value);
        }

        return await query
            .OrderByDescending(sm => sm.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountMovementsAsync(Guid tenantId, Guid? branchId, Guid? productId, string? movementType, DateTimeOffset? startDate, DateTimeOffset? endDate, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Where(sm => sm.TenantId == tenantId && sm.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(sm => sm.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            query = query.Where(sm => sm.MovementType == movementType);
        }

        if (startDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt <= endDate.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

}
