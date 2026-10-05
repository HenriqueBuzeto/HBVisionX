using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities.Inventory;

public class StockInventoryScope : AuditableEntity
{
    public Guid InventoryId { get; set; }
    
    // Type of scope: WAREHOUSE, CATEGORY, BRAND, SPECIFIC_PRODUCTS
    public string ScopeType { get; set; } = string.Empty; 
    
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }
    
    // For SPECIFIC_PRODUCTS
    public List<Guid>? ProductIds { get; set; }
    
    public bool IncludeItemsWithZeroBalance { get; set; }
    
    public StockInventory? Inventory { get; set; }
}
