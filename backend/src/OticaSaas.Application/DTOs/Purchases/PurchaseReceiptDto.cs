using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public class PurchaseReceiptDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public Guid? PurchaseOrderId { get; set; }
    public Guid? ManualAuthorizationId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    
    public DateTimeOffset? ReceivedAt { get; set; }
    public Guid? ReceivedById { get; set; }
    public Guid? CarrierId { get; set; }
    public int VolumesCount { get; set; }
    public string? Notes { get; set; }
    public long Version { get; set; }

    public List<PurchaseReceiptItemDto> Items { get; set; } = new();
}

public class PurchaseReceiptItemDto
{
    public Guid Id { get; set; }
    public Guid? PurchaseOrderItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string? SupplierProductCode { get; set; }
    public string Description { get; set; } = string.Empty;

    public string PurchaseUnitOfMeasure { get; set; } = string.Empty;
    public string StockUnitOfMeasure { get; set; } = string.Empty;
    public decimal ConversionFactor { get; set; }

    public decimal QuantityPhysicallyReceived { get; set; }
    public decimal QuantityInStockUnit { get; set; }
    public decimal? ExpectedUnitCost { get; set; } // Nullable to allow hiding cost

    public List<PurchaseReceiptItemDispositionDto> Dispositions { get; set; } = new();
}

public class PurchaseReceiptItemDispositionDto
{
    public Guid Id { get; set; }
    public string DispositionType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ReasonId { get; set; }
    public string? Notes { get; set; }
}
