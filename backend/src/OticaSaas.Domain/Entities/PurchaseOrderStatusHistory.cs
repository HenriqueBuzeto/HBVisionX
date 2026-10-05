using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseOrderStatusHistory : AuditableEntity
{
    public Guid PurchaseOrderId { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string NextStatus { get; set; } = string.Empty;
    public Guid ChangedBy { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Reason { get; set; }

    public PurchaseOrder? PurchaseOrder { get; set; }
}
