using System;

namespace OticaSaas.Domain.Entities;

public class SalesOrderItem : AuditableEntity
{
    public Guid SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }

    // E.g., PRODUCT, SERVICE, etc.
    public string ItemType { get; set; } = "PRODUCT";
    
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    
    public Guid? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    
    // Line level discount
    public DiscountType DiscountType { get; set; } = DiscountType.None;
    public decimal DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }

    // (Quantity * UnitPrice) - DiscountAmount
    public decimal LineTotal { get; set; }
}
