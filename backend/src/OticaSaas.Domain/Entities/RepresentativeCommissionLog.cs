using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class RepresentativeCommissionLog
{
    [Key]
    public Guid Id { get; set; }

    public Guid PartnerRepresentativeId { get; set; }
    public Guid SubscriptionInvoiceId { get; set; }

    public decimal CommissionAmount { get; set; }
    public DateTimeOffset? PaidAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public PartnerRepresentative? PartnerRepresentative { get; set; }
    public SubscriptionInvoice? SubscriptionInvoice { get; set; }
}
