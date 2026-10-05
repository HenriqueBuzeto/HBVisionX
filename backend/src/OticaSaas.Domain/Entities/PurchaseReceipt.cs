using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceipt : AuditableEntity
{
    public Guid BranchId { get; set; }
    public string SourceType { get; set; } = "PURCHASE_ORDER"; // PURCHASE_ORDER, MANUAL_AUTHORIZED
    public Guid? PurchaseOrderId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? ManualAuthorizationId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public PurchaseReceiptStatus Status { get; set; } = PurchaseReceiptStatus.Draft;
    
    public DateTimeOffset? ReceivedAt { get; set; }
    public Guid? ReceivedById { get; set; }
    public Guid? CarrierId { get; set; }
    public int VolumesCount { get; set; }
    public string? Notes { get; set; }
    public long Version { get; set; } = 1;

    public PurchaseOrder? PurchaseOrder { get; set; }
    public SupplierInvoice? SupplierInvoice { get; set; }
    public ICollection<PurchaseReceiptItem> Items { get; set; } = new List<PurchaseReceiptItem>();
}
