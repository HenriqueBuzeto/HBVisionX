using System;

namespace OticaSaas.Domain.Entities.Inventory;

public class StockInventoryStatusHistory : AuditableEntity
{
    public Guid InventoryId { get; set; }
    
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    
    public string? Reason { get; set; }
    public Guid ChangedByUserId { get; set; }
    
    public StockInventory? Inventory { get; set; }
}
