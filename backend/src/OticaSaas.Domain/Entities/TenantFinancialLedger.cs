using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantFinancialLedger : BaseEntity
{
    public Guid TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    [Required]
    [MaxLength(50)]
    public string TransactionType { get; set; } = string.Empty; // ChargeCreated, PaymentReceived, etc.

    [Required]
    [MaxLength(50)]
    public string ReferenceType { get; set; } = string.Empty; // SubscriptionInvoice, etc.

    public Guid ReferenceId { get; set; }

    public decimal PreviousBalance { get; set; }
    public decimal Amount { get; set; }
    public decimal NewBalance { get; set; }

    public Guid PerformedBy { get; set; }
    public DateTimeOffset PerformedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public string Description { get; set; } = string.Empty;

    public string? MetadataJson { get; set; }
}
