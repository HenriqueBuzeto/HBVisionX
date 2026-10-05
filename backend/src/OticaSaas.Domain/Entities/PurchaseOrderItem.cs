using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseOrderItem : AuditableEntity
{
    public Guid PurchaseOrderId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string? SupplierProductCode { get; set; }
    public string UnitOfMeasure { get; set; } = "UN";
    public string Description { get; set; } = string.Empty;
    
    // Precision matching planning
    public decimal QuantityOrdered { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal QuantityCanceled { get; set; }
    public decimal UnitCost { get; set; } // numeric(18,6) in mapping
    public decimal DiscountAmount { get; set; }
    public decimal AdditionalAmount { get; set; }
    public decimal TotalCost { get; set; } // QuantityOrdered * UnitCost - Discount + Additional
    public string? ItemNotes { get; set; }

    public PurchaseOrder? PurchaseOrder { get; set; }
    public Product? Product { get; set; }
    
    public decimal QuantityPending => Math.Max(0, QuantityOrdered - QuantityReceived - QuantityCanceled);
}
