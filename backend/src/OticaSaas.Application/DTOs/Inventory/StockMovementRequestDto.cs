using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DTOs.Inventory;

public class StockMovementRequestDto
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal PhysicalDelta { get; set; }
    public decimal ReservedDelta { get; set; }
    public decimal BlockedDelta { get; set; }
    public decimal QuarantineDelta { get; set; }

    public string MovementType { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? SourceModule { get; set; }
    
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public Guid? UserId { get; set; }
    public string? CorrelationId { get; set; }
    public string PostingId { get; set; } = string.Empty;
    public Guid? ReversalOfMovementId { get; set; }

    public decimal? UnitCost { get; set; }
    public string? ValuationSource { get; set; }
    public string? CostStatus { get; set; }
}

public class StockMovementResultDto
{
    public bool Success { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    
    public Guid? MovementId { get; set; }
    public decimal ResultingAvailableQuantity { get; set; }
}

public class StockAdjustmentRequestDto
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal TargetPhysicalQuantity { get; set; }
    
    public string ReasonCode { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public Guid? UserId { get; set; }
    public string? CorrelationId { get; set; }
    public string PostingId { get; set; } = string.Empty;
}
