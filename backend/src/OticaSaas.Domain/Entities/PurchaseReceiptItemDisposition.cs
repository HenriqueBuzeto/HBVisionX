using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptItemDisposition : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptItemId { get; set; }
    public string DispositionType { get; set; } = "ACCEPTED"; // ACCEPTED, QUARANTINED, REFUSED_AT_DOCK
    public decimal Quantity { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ReasonId { get; set; }
    public string? Notes { get; set; }

    public PurchaseReceiptItem? PurchaseReceiptItem { get; set; }
    public Warehouse? Warehouse { get; set; }
}
