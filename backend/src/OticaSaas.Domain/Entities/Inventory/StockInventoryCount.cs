using System;

namespace OticaSaas.Domain.Entities.Inventory;

public class StockInventoryCount : AuditableEntity
{
    public Guid InventoryItemId { get; set; }
    
    // Attempt number (1st count, 2nd count, etc)
    public int CountNumber { get; set; }
    
    public decimal CountedQuantity { get; set; }
    
    public Guid CountedByUserId { get; set; }
    public DateTimeOffset CountedAt { get; set; }
    
    // Notes or divergence reason added during count
    public string? Notes { get; set; }
    
    public StockInventoryItem? InventoryItem { get; set; }
}
