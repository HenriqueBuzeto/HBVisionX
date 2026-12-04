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
        string? search,
        string? category,
        string? brand,
        string? status,
        string? lowStock,
        int page, 
        int pageSize, 
        bool canViewCost,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockBalances
            .Include(b => b.Branch)
            .Include(b => b.Warehouse)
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

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(b => b.Product != null && (b.Product.Name.ToLower().Contains(s) || (b.Product.Sku != null && b.Product.Sku.ToLower().Contains(s))));
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "all")
        {
            query = query.Where(b => b.Product != null && b.Product.Category != null && b.Product.Category.Name == category);
        }

        if (!string.IsNullOrWhiteSpace(brand) && brand != "all")
        {
            query = query.Where(b => b.Product != null && b.Product.Brand != null && b.Product.Brand.Name == brand);
        }

        if (!string.IsNullOrWhiteSpace(status) && status != "all")
        {
            query = query.Where(b => b.Status == status);
        }

        if (string.Equals(lowStock, "low", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b => (b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity) <= 2);
        }

        var total = await query.CountAsync(cancellationToken);

        // Obter políticas de estoque mínimo
        var policies = await _dbContext.ReplenishmentPolicies
            .AsNoTracking()
            .Where(rp => rp.TenantId == tenantId && rp.IsActive)
            .ToListAsync(cancellationToken);

        var policyMap = policies
            .GroupBy(p => (p.BranchId, p.ProductId))
            .ToDictionary(g => g.Key, g => g.First().MinimumStock);

        // Obter itens em trânsito
        var inTransitItems = await _dbContext.StockTransferItems
            .AsNoTracking()
            .Include(ti => ti.StockTransfer)
            .Where(ti => ti.StockTransfer.TenantId == tenantId &&
                         (ti.StockTransfer.Status == "DISPATCHED" || ti.StockTransfer.Status == "IN_TRANSIT" || ti.StockTransfer.Status == "PARTIALLY_RECEIVED"))
            .Select(ti => new {
                ti.StockTransfer.DestinationBranchId,
                ti.ProductId,
                InTransit = ti.DispatchedQuantity - ti.ReceivedQuantity
            })
            .ToListAsync(cancellationToken);

        var inTransitMap = inTransitItems
            .GroupBy(x => (x.DestinationBranchId, x.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.InTransit));

        // Calculate aggregate summary
        var aggregate = await query.GroupBy(b => 1).Select(g => new
        {
            TotalPhysical = g.Sum(b => b.PhysicalQuantity),
            TotalReserved = g.Sum(b => b.ReservedQuantity),
            TotalBlocked = g.Sum(b => b.BlockedQuantity + b.QuarantineQuantity),
            TotalValue = canViewCost ? (decimal?)g.Sum(b => (b.Product != null ? b.Product.Cost ?? 0 : 0) * (b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity)) : null
        }).FirstOrDefaultAsync(cancellationToken);

        var totalInTransitSum = inTransitItems.Sum(x => x.InTransit);

        var summary = new StockBalanceSummaryDto
        {
            TotalSkus = total,
            TotalPhysical = aggregate?.TotalPhysical ?? 0,
            TotalReserved = aggregate?.TotalReserved ?? 0,
            TotalBlocked = aggregate?.TotalBlocked ?? 0,
            TotalAvailable = (aggregate?.TotalPhysical ?? 0) - (aggregate?.TotalReserved ?? 0) - (aggregate?.TotalBlocked ?? 0),
            TotalInTransit = totalInTransitSum,
            BelowMinimumCount = 0,
            TotalValue = aggregate?.TotalValue
        };

        var rawItems = await query
            .OrderBy(b => b.ProductId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(b => {
            policyMap.TryGetValue((b.BranchId, b.ProductId), out var minStock);
            inTransitMap.TryGetValue((b.BranchId, b.ProductId), out var inTransit);

            var available = b.PhysicalQuantity - b.ReservedQuantity - b.BlockedQuantity - b.QuarantineQuantity;
            if (minStock > 0 && available < minStock)
            {
                summary.BelowMinimumCount++;
            }

            return new StockBalanceDto
            {
                TenantId = b.TenantId,
                BranchId = b.BranchId,
                BranchName = b.Branch?.Name,
                WarehouseId = b.WarehouseId,
                WarehouseName = b.Warehouse?.Name,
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
                AvailableQuantity = available,
                InTransitQuantity = inTransit,
                MinimumStock = minStock,
                Status = b.Status,

                AverageCost = canViewCost ? (b.Product != null ? b.Product.Cost : null) : null,
                InventoryValue = canViewCost ? ((b.Product != null ? b.Product.Cost : 0) * available) : null
            };
        }).ToList();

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
