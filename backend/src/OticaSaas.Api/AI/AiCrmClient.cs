using System.Text;
using System.Text.Json;

namespace OticaSaas.Api.AI;

public sealed class AiCrmClient : IAiCrmClient
{
    private readonly HttpClient _httpClient;
    private readonly string _aiServiceUrl;
    private readonly string _apiKey;

    public AiCrmClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        var url = configuration["AI_SERVICE_INTERNAL_URL"] ?? configuration["AI:ServiceUrl"];
        if (string.IsNullOrWhiteSpace(url) && configuration["VERCEL"] == "1")
            throw new InvalidOperationException("AI service binding is missing.");
        if (!Uri.TryCreate(url ?? "http://localhost:8001", UriKind.Absolute, out var serviceUri)
            || (serviceUri.Scheme != Uri.UriSchemeHttp && serviceUri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(serviceUri.UserInfo) || !string.IsNullOrEmpty(serviceUri.Query)
            || !string.IsNullOrEmpty(serviceUri.Fragment))
            throw new InvalidOperationException("Invalid AI service URL.");
        _aiServiceUrl = serviceUri.AbsoluteUri.TrimEnd('/');
        _apiKey = configuration["AI:ApiKey"] ?? configuration["AI_INTERNAL_API_KEY"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("AI service credential is missing.");
    }

    public async Task<CustomerSummaryResponse> GetCustomerSummaryAsync(CustomerSummaryRequest request, CancellationToken cancellationToken = default)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_aiServiceUrl}/ai/customer/summary");
        httpRequest.Headers.Add("X-API-Key", _apiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<CustomerSummaryResponse>(content) ?? new CustomerSummaryResponse();
    }

    public async Task<ClassifyResponseResponse> ClassifyResponseAsync(ClassifyResponseRequest request, CancellationToken cancellationToken = default)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_aiServiceUrl}/ai/crm/classify-response");
        httpRequest.Headers.Add("X-API-Key", _apiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<ClassifyResponseResponse>(content) ?? new ClassifyResponseResponse();
    }

    public async Task<GenerateMessageResponse> GenerateMessageAsync(GenerateMessageRequest request, CancellationToken cancellationToken = default)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_aiServiceUrl}/ai/crm/generate-message");
        httpRequest.Headers.Add("X-API-Key", _apiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<GenerateMessageResponse>(content) ?? new GenerateMessageResponse();
    }
}
