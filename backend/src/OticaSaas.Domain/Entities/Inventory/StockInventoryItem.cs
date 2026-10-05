using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities.Inventory;

public class StockInventoryItem : AuditableEntity
{
    public Guid InventoryId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public bool IsUnexpected { get; set; } // If scanned but not in original scope

    // Values strictly at the moment of the Snapshot (StartInventory)
    public decimal SnapshotQuantity { get; set; }
    public DateTimeOffset? SnapshotAt { get; set; }
    public long? SnapshotLedgerSequence { get; set; }
    
    // Values at the moment the final count is locked
    public decimal? FinalCountedQuantity { get; set; }
    public DateTimeOffset? FinalCountedAt { get; set; }
    
    // ExpectedQuantity at the exact moment of FinalCountedAt (SnapshotQuantity + SUM(PhysicalDelta from SnapshotLedgerSequence to FinalCountedAt))
    public decimal? ExpectedAtFinalCount { get; set; }
    
    // FinalCountedQuantity - ExpectedAtFinalCount
    public decimal? DifferenceQuantity { get; set; }
    
    // INVENTORY_ADJUSTMENT_OUT or _IN linked movement if difference != 0
    public Guid? AdjustmentMovementId { get; set; }

    public StockInventory? Inventory { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    
    public ICollection<StockInventoryCount> Counts { get; set; } = new List<StockInventoryCount>();
}
