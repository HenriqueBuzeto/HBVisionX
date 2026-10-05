using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptStatusHistory : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public string? PreviousStatus { get; set; }
    public string NextStatus { get; set; } = string.Empty;
    public Guid ChangedBy { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Reason { get; set; }
    public long ReceiptVersion { get; set; }
    public Guid? CorrelationId { get; set; }
}
