using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Services.Inventory;

public interface IInventoryQueryService
{
    Task<StockBalancesResponseDto> GetBalancesAsync(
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
        CancellationToken cancellationToken = default);

    Task<PaginatedList<StockMovementDto>> GetMovementsAsync(
        Guid tenantId,
        Guid? branchId,
        Guid? productId,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

public class PaginatedList<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class StockBalanceDto
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    
    public string ProductName { get; set; } = "";
    public string? Sku { get; set; }
    public string? Reference { get; set; }
    public string? BrandName { get; set; }
    public string? CategoryName { get; set; }
    public string? Barcode { get; set; }

    public decimal PhysicalQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal BlockedQuantity { get; set; }
    public decimal QuarantineQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal InTransitQuantity { get; set; }
    public decimal MinimumStock { get; set; }
    public string Status { get; set; } = "";

    public decimal? AverageCost { get; set; }
    public decimal? InventoryValue { get; set; }
}

public class StockBalancesResponseDto : PaginatedList<StockBalanceDto>
{
    public StockBalanceSummaryDto Summary { get; set; } = new();
}

public class StockBalanceSummaryDto
{
    public int TotalSkus { get; set; }
    public decimal TotalPhysical { get; set; }
    public decimal TotalReserved { get; set; }
    public decimal TotalAvailable { get; set; }
    public decimal TotalBlocked { get; set; }
    public decimal TotalInTransit { get; set; }
    public int BelowMinimumCount { get; set; }
    public decimal? TotalValue { get; set; }
}

public class StockMovementDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string MovementType { get; set; } = "";
    
    public decimal PhysicalDelta { get; set; }
    public decimal ReservedDelta { get; set; }
    public decimal BlockedDelta { get; set; }
    public decimal QuarantineDelta { get; set; }

    public decimal PhysicalAfter { get; set; }
    
    public string ReferenceType { get; set; } = "";
    public Guid? ReferenceId { get; set; }
    public string SourceModule { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
}
