using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OticaSaas.Api.WhatsApp;

public sealed class MetaProvider : IWhatsAppProvider
{
    private readonly HttpClient _httpClient;
    private readonly WhatsAppProviderOptions _options;

    public string ProviderName => "meta";

    public MetaProvider(HttpClient httpClient, IOptions<WhatsAppProviderOptions> options)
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
                messaging_product = "whatsapp",
                to = request.To,
                type = string.IsNullOrWhiteSpace(request.MediaUrl) ? "text" : request.MediaType,
                text = string.IsNullOrWhiteSpace(request.MediaUrl) ? new { body = request.Message } : null,
                image = request.MediaType == "image" ? new { link = request.MediaUrl, caption = request.Caption } : null,
                video = request.MediaType == "video" ? new { link = request.MediaUrl, caption = request.Caption } : null,
                document = request.MediaType == "document" ? new { link = request.MediaUrl, caption = request.Caption } : null
            };

            var url = $"https://graph.facebook.com/v18.0/{_options.Meta.PhoneNumberId}/messages";
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Headers.Add("Authorization", $"Bearer {_options.Meta.AccessToken}");
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new SendMessageResult
                {
                    Success = false,
                    ErrorMessage = $"Meta API error: {response.StatusCode} - {responseContent}"
                };
            }

            var jsonResponse = JsonSerializer.Deserialize<JsonDocument>(responseContent);
            var messageId = jsonResponse?.RootElement.GetProperty("messages")[0].GetProperty("id").GetString();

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
            var url = $"https://graph.facebook.com/v18.0/{_options.Meta.PhoneNumberId}/phone_numbers/{phoneNumber}";
            var httpRequest = new HttpRequestMessage(HttpMethod.Get, url);
            httpRequest.Headers.Add("Authorization", $"Bearer {_options.Meta.AccessToken}");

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
            var isValid = jsonResponse?.RootElement.GetProperty("data")[0].GetProperty("is_valid").GetBoolean() ?? false;
            var isOnWhatsApp = jsonResponse?.RootElement.GetProperty("data")[0].GetProperty("is_on_whatsapp").GetBoolean() ?? false;

            return new CheckNumberResult
            {
                IsValid = isValid,
                IsOnWhatsApp = isOnWhatsApp,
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
        // Meta webhooks are handled separately via dedicated endpoint
        return new WebhookResult
        {
            Processed = true,
            Response = "Webhook processed"
        };
    }
}
