namespace OticaSaas.Domain.Entities;

public sealed class SubscriptionInvoice : AuditableEntity
{
    public Guid SubscriptionId { get; set; }

    public string Status { get; set; } = "open";

    public string Competence { get; set; } = string.Empty;

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTimeOffset? PaidAt { get; set; }

    public DateTimeOffset? OverdueAt { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";

    public string Provider { get; set; } = "none";
    public string? ProviderInvoiceId { get; set; }

    public string? ProviderStatus { get; set; }
    public string? PaymentLinkUrl { get; set; }
    public string? BoletoUrl { get; set; }
    public string? PixCopyPaste { get; set; }

    public string? ProviderPayload { get; set; }

    public Subscription? Subscription { get; set; }
    public Tenant? Tenant { get; set; }

    public string? InvoiceNumber { get; set; }
    public string? BillingCycle { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? LastNotificationSentAt { get; set; }
    public string? PixQrCode { get; set; }
}
