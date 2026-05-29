using System.Text.Json;

namespace OticaSaas.Api.WhatsApp;

public sealed class EvolutionProvider : IWhatsAppProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _instanceUrl;

    public string ProviderName => "evolution";

    public EvolutionProvider(HttpClient httpClient, string apiKey, string instanceUrl)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _instanceUrl = instanceUrl;
    }

    public async Task<SendMessageResult> SendMessageAsync(SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new
            {
                number = request.To,
                text = request.Message,
                mediaUrl = request.MediaUrl,
                mediaType = request.MediaType,
                caption = request.Caption
            };

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_instanceUrl}/message/sendText/{_apiKey}");
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new SendMessageResult
                {
                    Success = false,
                    ErrorMessage = $"Evolution API error: {response.StatusCode} - {responseContent}"
                };
            }

            var jsonResponse = JsonSerializer.Deserialize<JsonDocument>(responseContent);
            var messageId = jsonResponse?.RootElement.GetProperty("key").GetProperty("id").GetString();

            return new SendMessageResult
            {
                Success = true,
                MessageId = messageId,
                SentAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            return new SendMessageResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<CheckNumberResult> CheckNumberAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        try
        {
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"{_instanceUrl}/checkNumber/{phoneNumber}/{_apiKey}");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new CheckNumberResult
                {
                    IsValid = false,
                    IsOnWhatsApp = false
                };
            }

            var jsonResponse = JsonSerializer.Deserialize<JsonDocument>(responseContent);
            var isValid = jsonResponse?.RootElement.GetProperty("exists").GetBoolean() ?? false;

            return new CheckNumberResult
            {
                IsValid = isValid,
                IsOnWhatsApp = isValid,
                FormattedNumber = phoneNumber
            };
        }
        catch (Exception)
        {
            return new CheckNumberResult
            {
                IsValid = false,
                IsOnWhatsApp = false
            };
        }
    }

    public async Task<WebhookResult> ProcessWebhookAsync(WebhookRequest request, CancellationToken cancellationToken = default)
    {
        // Evolution API webhooks are handled separately via dedicated endpoint
        return new WebhookResult
        {
            Processed = true,
            Response = "Webhook processed"
        };
    }
}
