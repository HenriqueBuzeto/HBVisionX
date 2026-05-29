namespace OticaSaas.Domain.Entities;

public sealed class PaymentWebhookEvent : BaseEntity
{
    public string Provider { get; set; } = "asaas";
    public string EventId { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? ProcessingError { get; set; }
}
