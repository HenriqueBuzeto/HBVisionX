using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Inventory;

public class InventoryQueryService : IInventoryQueryService
{
    private readonly AppDbContext _dbContext;

    public InventoryQueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockBalancesResponseDto> GetBalancesAsync(
        Guid tenantId, 
        Guid? branchId, 
        Guid? warehouseId, 
        Guid? productId, 
        int page, 
        int pageSize, 
        bool canViewCost,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockBalances
            .Include(b => b.Product)
                .ThenInclude(p => p!.Brand)
            .Include(b => b.Product)
                .ThenInclude(p => p!.Category)
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null);

        if (branchId.HasValue)
            query = query.Where(b => b.BranchId == branchId.Value);
            
        if (warehouseId.HasValue)
            query = query.Where(b => b.WarehouseId == warehouseId.Value);

        if (productId.HasValue)
            query = query.Where(b => b.ProductId == productId.Value);

        var total = await query.CountAsync(cancellationToken);

        // Calculate aggregate summary
        var aggregate = await query.GroupBy(b => 1).Select(g => new
        {
            TotalPhysical = g.Sum(b => b.PhysicalQuantity),
            TotalReserved = g.Sum(b => b.ReservedQuantity),
            TotalValue = canViewCost ? (decimal?)g.Sum(b => (b.Product != null ? b.Product.Cost ?? 0 : 0) * (b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity)) : null
        }).FirstOrDefaultAsync(cancellationToken);

        var summary = new StockBalanceSummaryDto
        {
            TotalSkus = total,
            TotalPhysical = aggregate?.TotalPhysical ?? 0,
            TotalReserved = aggregate?.TotalReserved ?? 0,
            TotalAvailable = (aggregate?.TotalPhysical ?? 0) - (aggregate?.TotalReserved ?? 0), // Simplified, ideally subtract blocked/quarantine if available in query
            TotalValue = aggregate?.TotalValue
        };

        var items = await query
            .OrderBy(b => b.ProductId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new StockBalanceDto
            {
                TenantId = b.TenantId,
                BranchId = b.BranchId,
                WarehouseId = b.WarehouseId,
                ProductId = b.ProductId,
                ProductVariantId = b.ProductVariantId,
                
                ProductName = b.Product != null ? b.Product.Name : "",
                Sku = b.Product != null ? b.Product.Sku : null,
                Reference = null,
                BrandName = b.Product != null && b.Product.Brand != null ? b.Product.Brand.Name : null,
                CategoryName = b.Product != null && b.Product.Category != null ? b.Product.Category.Name : null,

                PhysicalQuantity = b.PhysicalQuantity,
                ReservedQuantity = b.ReservedQuantity,
                BlockedQuantity = b.BlockedQuantity,
                QuarantineQuantity = b.QuarantineQuantity,
                AvailableQuantity = b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity,
                Status = b.Status,

                AverageCost = canViewCost ? (b.Product != null ? b.Product.Cost : null) : null,
                InventoryValue = canViewCost ? ((b.Product != null ? b.Product.Cost : 0) * (b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity)) : null
            })
            .ToListAsync(cancellationToken);

        return new StockBalancesResponseDto
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
            Summary = summary
        };
    }

    public async Task<PaginatedList<StockMovementDto>> GetMovementsAsync(
        Guid tenantId,
        Guid? branchId,
        Guid? productId,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockMovements.AsNoTracking().Where(m => m.TenantId == tenantId && m.DeletedAt == null);

        if (branchId.HasValue)
            query = query.Where(m => m.BranchId == branchId.Value);

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        if (startDate.HasValue)
            query = query.Where(m => m.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(m => m.CreatedAt <= endDate.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new StockMovementDto
            {
                Id = m.Id,
                TenantId = m.TenantId,
                BranchId = m.BranchId,
                WarehouseId = m.WarehouseId,
                ProductId = m.ProductId,
                ProductVariantId = m.ProductVariantId,
                MovementType = m.MovementType,
                PhysicalDelta = m.PhysicalDelta,
                ReservedDelta = m.ReservedDelta,
                BlockedDelta = m.BlockedDelta,
                QuarantineDelta = m.QuarantineDelta,
                PhysicalAfter = m.PhysicalAfter,
                ReferenceType = m.ReferenceType ?? "",
                ReferenceId = m.ReferenceId,
                SourceModule = m.SourceModule ?? "",
                Reason = m.Reason ?? "",
                CreatedAt = m.CreatedAt,
                CreatedBy = m.UserId ?? Guid.Empty
            })
            .ToListAsync(cancellationToken);

        return new PaginatedList<StockMovementDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
