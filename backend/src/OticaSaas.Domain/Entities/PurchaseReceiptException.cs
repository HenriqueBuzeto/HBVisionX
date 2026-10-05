using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptException : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid PurchaseReceiptItemId { get; set; }
    public string ExceptionType { get; set; } = "OVER_RECEIPT";
    public decimal ExcessQuantity { get; set; }

    public Guid? TolerancePolicyId { get; set; }
    public string? ToleranceTypeSnapshot { get; set; }
    public decimal? ToleranceValueSnapshot { get; set; }
    public decimal? AllowedQuantitySnapshot { get; set; }
    public decimal? PendingQuantitySnapshot { get; set; }
    public decimal? PhysicallyReceivedQuantitySnapshot { get; set; }
    public long ReceiptVersion { get; set; }

    public string? RequestedReason { get; set; }
    public bool WasOverride { get; set; } = false;
    public string Status { get; set; } = "PENDING"; // PENDING, APPROVED, REJECTED, INVALIDATED

    public Guid RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }

    public DateTimeOffset? InvalidatedAt { get; set; }
    public Guid? InvalidatedBy { get; set; }
    public string? InvalidationReason { get; set; }
}
