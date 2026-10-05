using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptManualApproval : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public long ReceiptVersion { get; set; }
    public string Status { get; set; } = "PENDING"; // PENDING, APPROVED, REJECTED, INVALIDATED
    
    public Guid RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? RequestReason { get; set; }
    
    public Guid? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
    public bool IsOverride { get; set; } = false;

    public DateTimeOffset? InvalidatedAt { get; set; }
    public Guid? InvalidatedBy { get; set; }
    public string? InvalidationReason { get; set; }
}
