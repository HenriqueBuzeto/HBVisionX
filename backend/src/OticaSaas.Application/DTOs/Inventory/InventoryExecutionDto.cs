using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Inventory;

public class InventoryExecutionDto
{
    public Guid InventoryId { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<InventoryExecutionItemDto> Items { get; set; } = new();
}

public class InventoryExecutionItemDto
{
    public Guid ItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public decimal? CountedQuantity { get; set; }
    // VERY IMPORTANT: NO EXPECTED OR SNAPSHOT QUANTITIES ARE EXPOSED HERE! (Blind count maintained)
}
