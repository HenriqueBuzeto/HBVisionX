namespace OticaSaas.Api.Services.WhatsApp;

/// <summary>
/// Stub implementation of WhatsApp provider for development/testing.
/// Replace with actual Twilio or Z-API implementation in production.
/// </summary>
public sealed class StubWhatsAppProvider : IWhatsAppProvider
{
    public Task<WhatsAppMessageResult> SendMessageAsync(
        Guid tenantId,
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        // Stub: Just return success without actually sending
        var result = new WhatsAppMessageResult
        {
            Success = true,
            MessageId = Guid.NewGuid().ToString(),
            SentAt = DateTimeOffset.UtcNow
        };

        return Task.FromResult(result);
    }

    public Task<WhatsAppMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string phoneNumber,
        string templateName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        // Stub: Just return success without actually sending
        var result = new WhatsAppMessageResult
        {
            Success = true,
            MessageId = Guid.NewGuid().ToString(),
            SentAt = DateTimeOffset.UtcNow
        };

        return Task.FromResult(result);
    }

    public Task<bool> IsValidNumberAsync(
        string phoneNumber,
        CancellationToken cancellationToken = default)
    {
        // Stub: Assume valid if not empty
        return Task.FromResult(!string.IsNullOrWhiteSpace(phoneNumber));
    }

    public Task<WhatsAppMessageStatus> GetMessageStatusAsync(
        string messageId,
        CancellationToken cancellationToken = default)
    {
        // Stub: Return delivered status
        var status = new WhatsAppMessageStatus
        {
            MessageId = messageId,
            Status = "delivered",
            Timestamp = DateTimeOffset.UtcNow
        };

        return Task.FromResult(status);
    }
}
