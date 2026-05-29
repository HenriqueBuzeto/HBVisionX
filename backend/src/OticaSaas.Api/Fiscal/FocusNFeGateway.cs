using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace OticaSaas.Api.Fiscal;

public sealed class FocusNFeGateway
{
    private readonly AppDbContext _db;
    private readonly IOptions<FiscalProviderOptions> _fallback;
    private readonly IHttpClientFactory _httpClientFactory;

    public FocusNFeGateway(AppDbContext db, IOptions<FiscalProviderOptions> fallback, IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _fallback = fallback;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<FocusNfeConsultResult> ConsultNfceAsync(Guid tenantId, Guid branchId, Guid refId, CancellationToken ct)
    {
        var (baseUrl, apiKey) = await GetFocusSettingsAsync(tenantId, branchId, ct);
        var url = $"{baseUrl.TrimEnd('/')}/v2/nfce/{refId:D}?completa=1";

        var http = _httpClientFactory.CreateClient("fiscal.focus");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(apiKey + ":")));

        var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException($"Focus consult failed HTTP {(int)res.StatusCode}: {body}");

        return FocusNfeConsultResult.FromJson(body);
    }

    public async Task<byte[]> DownloadAsync(Guid tenantId, Guid branchId, string url, CancellationToken ct)
    {
        var (_, apiKey) = await GetFocusSettingsAsync(tenantId, branchId, ct);
        var http = _httpClientFactory.CreateClient("fiscal.focus");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(apiKey + ":")));

        var res = await http.SendAsync(req, ct);
        var bytes = await res.Content.ReadAsByteArrayAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            var preview = bytes.Length <= 16 * 1024 ? Encoding.UTF8.GetString(bytes) : $"<binary:{bytes.Length}>";
            throw new InvalidOperationException($"Focus download failed HTTP {(int)res.StatusCode}: {preview}");
        }

        return bytes;
    }

    public async Task<string> CancelNfceAsync(Guid tenantId, Guid branchId, Guid refId, string justificativa, CancellationToken ct)
    {
        var (baseUrl, apiKey) = await GetFocusSettingsAsync(tenantId, branchId, ct);
        var url = $"{baseUrl.TrimEnd('/')}/v2/nfce/{refId:D}";

        var http = _httpClientFactory.CreateClient("fiscal.focus");
        using var req = new HttpRequestMessage(HttpMethod.Delete, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(apiKey + ":")));
        req.Content = new StringContent(JsonSerializer.Serialize(new { justificativa }), Encoding.UTF8, "application/json");

        var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException($"Focus cancel failed HTTP {(int)res.StatusCode}: {body}");

        return body;
    }

    private async Task<(string BaseUrl, string ApiKey)> GetFocusSettingsAsync(Guid tenantId, Guid branchId, CancellationToken ct)
    {
        var row = await _db.FiscalProviderSettings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.BranchId == branchId && x.DeletedAt == null && x.Status == "active")
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct);

        var baseUrl = row?.BaseUrl ?? _fallback.Value.FocusNFe.BaseUrl ?? "";
        var apiKey = row?.ApiKey ?? _fallback.Value.FocusNFe.ApiKey ?? "";

        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException("Focus BaseUrl não configurada.");
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Focus ApiKey não configurada.");

        return (baseUrl, apiKey);
    }
}

public sealed record FocusNfeConsultResult(
    string? Status,
    string? SefazStatus,
    string? SefazMessage,
    string? Chave,
    string? Protocolo,
    string? XmlUrl,
    string? DanfeUrl,
    string? CancelXmlUrl)
{
    public static FocusNfeConsultResult FromJson(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        string? Get(string name)
        {
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty(name, out var p)) return null;
            return p.ValueKind == JsonValueKind.String ? p.GetString() : p.GetRawText();
        }

        return new FocusNfeConsultResult(
            Status: Get("status"),
            SefazStatus: Get("status_sefaz"),
            SefazMessage: Get("mensagem_sefaz"),
            Chave: Get("chave_nfe") ?? Get("chave") ?? Get("access_key"),
            Protocolo: Get("protocolo") ?? Get("numero_protocolo"),
            XmlUrl: Get("caminho_xml_nota_fiscal"),
            DanfeUrl: Get("caminho_danfe"),
            CancelXmlUrl: Get("caminho_xml_cancelamento"));
    }
}
