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
        _aiServiceUrl = configuration["AI:ServiceUrl"] ?? "http://localhost:8001";
        _apiKey = configuration["AI:ApiKey"] ?? "internal-api-key";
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
