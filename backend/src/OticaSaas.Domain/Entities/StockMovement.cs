namespace OticaSaas.Domain.Entities;

public class StockMovement : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public long LedgerSequence { get; set; }

    public decimal PhysicalDelta { get; set; }
    public decimal ReservedDelta { get; set; }
    public decimal BlockedDelta { get; set; }
    public decimal QuarantineDelta { get; set; }

    public decimal PhysicalBefore { get; set; }
    public decimal PhysicalAfter { get; set; }
    public decimal ReservedBefore { get; set; }
    public decimal ReservedAfter { get; set; }
    public decimal BlockedBefore { get; set; }
    public decimal BlockedAfter { get; set; }
    public decimal QuarantineBefore { get; set; }
    public decimal QuarantineAfter { get; set; }

    public string MovementType { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public Guid? UserId { get; set; }

    public string Status { get; set; } = "posted";
    public string CostStatus { get; set; } = "UNAVAILABLE"; // FINAL, UNAVAILABLE
    public decimal? UnitCost { get; set; }
    public decimal? ValueDelta { get; set; }
    public string? ValuationSource { get; set; } // INVENTORY_WEIGHTED_AVERAGE, UNAVAILABLE
    public decimal? AverageCostBefore { get; set; }
    public decimal? AverageCostAfter { get; set; }

    public string? PostingId { get; set; }
    public string? CorrelationId { get; set; }

    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
    public Warehouse? Warehouse { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public Guid? ReversalOfMovementId { get; set; }

    public string? SourceModule { get; set; }
}
