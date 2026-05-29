using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OticaSaas.Api.WhatsApp;

public sealed class ZApiProvider : IWhatsAppProvider
{
    private readonly HttpClient _httpClient;
    private readonly WhatsAppProviderOptions _options;

    public string ProviderName => "zapi";

    public ZApiProvider(HttpClient httpClient, IOptions<WhatsAppProviderOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<SendMessageResult> SendMessageAsync(SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new
            {
                phone = request.To,
                message = request.Message,
                mediaUrl = request.MediaUrl,
                mediaType = request.MediaType,
                caption = request.Caption
            };

            var url = $"https://api.z-api.io/instances/{_options.ZApi.InstanceId}/token/{_options.ZApi.ApiKey}/send-text";
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new SendMessageResult
                {
                    Success = false,
                    ErrorMessage = $"Z-API error: {response.StatusCode} - {responseContent}"
                };
            }

            var jsonResponse = JsonSerializer.Deserialize<JsonDocument>(responseContent);
            var messageId = jsonResponse?.RootElement.GetProperty("messageId").GetString();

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
            var url = $"https://api.z-api.io/instances/{_options.ZApi.InstanceId}/token/{_options.ZApi.ApiKey}/phone-exists/{phoneNumber}";
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, url);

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
        // Z-API webhooks are handled separately via dedicated endpoint
        return new WebhookResult
        {
            Processed = true,
            Response = "Webhook processed"
        };
    }
}
