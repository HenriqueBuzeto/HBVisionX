using System;

namespace OticaSaas.Application.DTOs.Purchases;

public class PurchaseReceiptExceptionDto
{
    public Guid Id { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid PurchaseReceiptItemId { get; set; }
    public string ExceptionType { get; set; } = string.Empty;
    public decimal ExcessQuantity { get; set; }

    public Guid? TolerancePolicyId { get; set; }
    public string? ToleranceTypeSnapshot { get; set; }
    public decimal? ToleranceValueSnapshot { get; set; }
    public decimal? AllowedQuantitySnapshot { get; set; }
    public decimal? PendingQuantitySnapshot { get; set; }
    public decimal? PhysicallyReceivedQuantitySnapshot { get; set; }
    public long ReceiptVersion { get; set; }

    public string? RequestedReason { get; set; }
    public bool WasOverride { get; set; }
    public string Status { get; set; } = string.Empty;

    public Guid RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
}
