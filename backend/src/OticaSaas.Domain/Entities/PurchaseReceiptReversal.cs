using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptReversal : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid PostingId { get; set; }
    public string Reason { get; set; } = string.Empty;
    
    public Guid ExecutedBy { get; set; }
    public DateTimeOffset ExecutedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Status { get; set; } = "POSTED"; // PENDING, POSTED, FAILED
    public string? FailureReason { get; set; }
    public long Version { get; set; } = 1;
}
