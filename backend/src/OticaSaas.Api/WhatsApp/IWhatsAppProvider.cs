namespace OticaSaas.Api.WhatsApp;

public interface IWhatsAppProvider
{
    string ProviderName { get; }
    Task<SendMessageResult> SendMessageAsync(SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<CheckNumberResult> CheckNumberAsync(string phoneNumber, CancellationToken cancellationToken = default);
    Task<WebhookResult> ProcessWebhookAsync(WebhookRequest request, CancellationToken cancellationToken = default);
}

public sealed class SendMessageRequest
{
    public string To { get; set; } = string.Empty; // Phone number with country code (e.g., +5511999999999)
    public string Message { get; set; } = string.Empty;
    public string? MediaUrl { get; set; }
    public string? MediaType { get; set; } // image, video, document
    public string? Caption { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

public sealed class SendMessageResult
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SentAt { get; set; }
}

public sealed class CheckNumberResult
{
    public bool IsValid { get; set; }
    public bool IsOnWhatsApp { get; set; }
    public string? FormattedNumber { get; set; }
}

public sealed class WebhookRequest
{
    public string EventType { get; set; } = string.Empty; // message, status, etc.
    public Dictionary<string, object> Data { get; set; } = new();
}

public sealed class WebhookResult
{
    public bool Processed { get; set; }
    public string? Response { get; set; }
}
