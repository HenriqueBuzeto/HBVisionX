using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities.Inventory;

public class StockInventory : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? WarehouseId { get; set; }

    public string InventoryNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "DRAFT";
    public string Name { get; set; } = string.Empty;
    
    public DateTimeOffset? PlannedDate { get; set; }
    
    public DateTimeOffset? SnapshotAt { get; set; }
    public long? SnapshotLedgerSequence { get; set; }
    
    public DateTimeOffset? PostedAt { get; set; }
    
    public string? CancelReason { get; set; }
    
    public StockInventoryScope Scope { get; set; } = null!;
    public ICollection<StockInventoryItem> Items { get; set; } = new List<StockInventoryItem>();
    public ICollection<StockInventoryStatusHistory> StatusHistories { get; set; } = new List<StockInventoryStatusHistory>();
    
    public Branch? Branch { get; set; }
    public Warehouse? Warehouse { get; set; }
}
