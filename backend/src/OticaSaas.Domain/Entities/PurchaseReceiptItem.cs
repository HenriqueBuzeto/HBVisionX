using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptItem : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid? PurchaseOrderItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string? SupplierProductCode { get; set; }
    public string Description { get; set; } = string.Empty;

    public string PurchaseUnitOfMeasure { get; set; } = "UN";
    public string StockUnitOfMeasure { get; set; } = "UN";
    public decimal ConversionFactor { get; set; } = 1;

    public decimal QuantityPhysicallyReceived { get; set; }
    public decimal QuantityInStockUnit { get; set; }
    public decimal ExpectedUnitCost { get; set; }

    public PurchaseReceipt? PurchaseReceipt { get; set; }
    public PurchaseOrderItem? PurchaseOrderItem { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public ICollection<PurchaseReceiptItemDisposition> Dispositions { get; set; } = new List<PurchaseReceiptItemDisposition>();
}
