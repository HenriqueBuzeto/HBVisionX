namespace OticaSaas.Domain.Entities;

public sealed class SubscriptionPayment : AuditableEntity
{
    public Guid InvoiceId { get; set; }

    public string Status { get; set; } = "paid";
    public string Method { get; set; } = "pix";

    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; }

    public string Provider { get; set; } = "none";
    public string? ProviderPaymentId { get; set; }

    public string? ProviderPayload { get; set; }

    public SubscriptionInvoice? Invoice { get; set; }
}
