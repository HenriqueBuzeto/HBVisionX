using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public class CreatePurchaseReceiptDto
{
    public Guid BranchId { get; set; }
    public string SourceType { get; set; } = "PURCHASE_ORDER"; // PURCHASE_ORDER, MANUAL_AUTHORIZED
    public Guid? PurchaseOrderId { get; set; }
    public Guid? ManualAuthorizationId { get; set; }
    public Guid? CarrierId { get; set; }
    public int VolumesCount { get; set; }
    public string? Notes { get; set; }
    public List<CreatePurchaseReceiptItemDto> Items { get; set; } = new();
}

public class CreatePurchaseReceiptItemDto
{
    public Guid? PurchaseOrderItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string? SupplierProductCode { get; set; }
    public string Description { get; set; } = string.Empty;

    public string PurchaseUnitOfMeasure { get; set; } = "UN";
    public string StockUnitOfMeasure { get; set; } = "UN";
    public decimal ConversionFactor { get; set; } = 1;

    public decimal QuantityPhysicallyReceived { get; set; }
    public List<CreatePurchaseReceiptItemDispositionDto> Dispositions { get; set; } = new();
}

public class CreatePurchaseReceiptItemDispositionDto
{
    public string DispositionType { get; set; } = "ACCEPTED"; // ACCEPTED, QUARANTINED, REFUSED_AT_DOCK
    public decimal Quantity { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ReasonId { get; set; }
    public string? Notes { get; set; }
}
