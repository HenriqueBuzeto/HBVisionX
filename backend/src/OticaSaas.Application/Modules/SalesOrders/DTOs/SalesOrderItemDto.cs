using System;

namespace OticaSaas.Application.Modules.SalesOrders.DTOs;

public class SalesOrderItemDto
{
    public string ItemType { get; set; } = "PRODUCT";
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
}
