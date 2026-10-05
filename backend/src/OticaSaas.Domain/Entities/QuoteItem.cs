using System;

namespace OticaSaas.Domain.Entities;

public class QuoteItem : AuditableEntity
{
    public Guid QuoteId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    // Snapshots
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string? VariantNameSnapshot { get; set; }
    public string? SkuSnapshot { get; set; }
    public decimal UnitPriceSnapshot { get; set; } // The base price at inclusion

    public decimal Quantity { get; set; }

    // Discount intent
    public DiscountType DiscountType { get; set; } = DiscountType.None;
    public decimal DiscountValue { get; set; } // Raw percentage or fixed amount input

    // Derived values
    public decimal GrossLineAmount { get; set; } // Quantity * UnitPriceSnapshot
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }

    public Quote? Quote { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? ItemType { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? Description { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal UnitPrice { get; set; }

    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
