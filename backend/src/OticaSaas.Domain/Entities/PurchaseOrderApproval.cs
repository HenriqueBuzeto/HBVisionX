using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseOrderApproval : AuditableEntity
{
    public Guid PurchaseOrderId { get; set; }
    public string Decision { get; set; } = "APPROVED"; // APPROVED, REJECTED, RETURNED_FOR_CORRECTION, PENDING
    public int ApprovalLevel { get; set; }
    public int Sequence { get; set; }
    public string? RequiredRole { get; set; }
    public decimal ApprovalLimit { get; set; }
    public long OrderVersion { get; set; }
    public string OrderSnapshotHash { get; set; } = string.Empty;
    public Guid DecidedBy { get; set; }
    public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Reason { get; set; }
    public bool IsOverride { get; set; } = false;
    
    // Invalidation columns for revision workflows
    public DateTimeOffset? InvalidatedAt { get; set; }
    public Guid? InvalidatedBy { get; set; }
    public string? InvalidationReason { get; set; }

    // Frozen policy requirements
    public bool RequiresDistinctApprover { get; set; } = true;
    public bool AllowsOwnApproval { get; set; } = false;

    public PurchaseOrder? PurchaseOrder { get; set; }
}
