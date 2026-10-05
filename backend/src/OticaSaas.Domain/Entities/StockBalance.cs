namespace OticaSaas.Domain.Entities;

public class StockBalance : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal PhysicalQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal BlockedQuantity { get; set; }
    public decimal QuarantineQuantity { get; set; }

    public decimal LegacyInTransferQuantity { get; set; }
    public decimal LegacyInConditionalQuantity { get; set; }
    public decimal LegacyConsignedQuantity { get; set; }

    public decimal AvailableQuantity => PhysicalQuantity - ReservedQuantity - BlockedQuantity - QuarantineQuantity;

    public decimal? AverageCost { get; set; }
    public string CostStatus { get; set; } = "UNAVAILABLE"; // FINAL, UNAVAILABLE
    public DateTimeOffset? CostUpdatedAt { get; set; }

    public decimal? InventoryValue => AverageCost.HasValue ? PhysicalQuantity * AverageCost.Value : null;

    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
    public Warehouse? Warehouse { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
