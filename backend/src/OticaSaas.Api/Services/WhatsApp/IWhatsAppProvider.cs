namespace OticaSaas.Api.Services.WhatsApp;

public interface IWhatsAppProvider
{
    /// <summary>
    /// Sends a WhatsApp message to a customer.
    /// </summary>
    Task<WhatsAppMessageResult> SendMessageAsync(
        Guid tenantId,
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a WhatsApp message with a template (for approved templates).
    /// </summary>
    Task<WhatsAppMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string phoneNumber,
        string templateName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a phone number is valid for WhatsApp.
    /// </summary>
    Task<bool> IsValidNumberAsync(
        string phoneNumber,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the status of a sent message.
    /// </summary>
    Task<WhatsAppMessageStatus> GetMessageStatusAsync(
        string messageId,
        CancellationToken cancellationToken = default);
}

public sealed class WhatsAppMessageResult
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset SentAt { get; set; }
}

public sealed class WhatsAppMessageStatus
{
    public string MessageId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // sent, delivered, read, failed
    public DateTimeOffset? Timestamp { get; set; }
}
