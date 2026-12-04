using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OticaSaas.Api.Billing;

public sealed class AsaasPaymentProvider : IPaymentProvider
{
    private readonly HttpClient _http;
    private readonly IOptions<PaymentProviderOptions> _options;
    private readonly ILogger<AsaasPaymentProvider> _logger;

    public AsaasPaymentProvider(HttpClient http, IOptions<PaymentProviderOptions> options, ILogger<AsaasPaymentProvider> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;

        var baseUrl = _options.Value.Asaas.BaseUrl;
        if (!string.IsNullOrWhiteSpace(baseUrl) && _http.BaseAddress is null)
        {
            _http.BaseAddress = new Uri(baseUrl);
        }
    }

    public string ProviderCode => "asaas";

    private string? GetApiKey() => _options.Value.Asaas.ApiKey;

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var req = new HttpRequestMessage(method, path);
        req.Headers.TryAddWithoutValidation("accept", "application/json");

        var apiKey = GetApiKey();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            req.Headers.TryAddWithoutValidation("access_token", apiKey);
        }

        return req;
    }

    public async Task<CreateOrGetCustomerResult> CreateOrGetCustomerAsync(CreateOrGetCustomerRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(GetApiKey()))
        {
            return new CreateOrGetCustomerResult(false, null, "Asaas ApiKey não configurada.", null);
        }

        try
        {
            var payload = new
            {
                name = request.Name,
                email = request.Email,
                phone = request.Phone,
                mobilePhone = request.Phone,
                cpfCnpj = request.CnpjRoot,
                externalReference = request.TenantId.ToString("N")
            };

            using var req = CreateRequest(HttpMethod.Post, "/v3/customers");
            req.Content = JsonContent.Create(payload);

            using var res = await _http.SendAsync(req, cancellationToken);
            var body = await res.Content.ReadAsStringAsync(cancellationToken);

            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("[asaas] erro ao criar customer: {Status} {Body}", (int)res.StatusCode, body);
                return new CreateOrGetCustomerResult(false, null, "Falha ao criar cliente no provedor de pagamento.", body);
            }

            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var id = doc.RootElement.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

            return new CreateOrGetCustomerResult(true, id, null, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[asaas] exception criando customer");
            return new CreateOrGetCustomerResult(false, null, "Erro ao criar cliente no provedor de pagamento.", null);
        }
    }

    public async Task<CreateInvoiceResult> CreateInvoiceAsync(CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(GetApiKey()))
        {
            return new CreateInvoiceResult(false, null, null, null, null, null, "Asaas ApiKey não configurada.", null);
        }

        try
        {
            var dueDate = request.DueDate.ToString("yyyy-MM-dd");

            // billingType UNDEFINED allows user to choose the method via payment link.
            var payload = new
            {
                customer = request.CustomerId,
                billingType = "UNDEFINED",
                value = request.Amount,
                dueDate,
                description = request.Description,
                externalReference = request.InvoiceId.ToString("N")
            };

            using var req = CreateRequest(HttpMethod.Post, "/v3/payments");
            req.Content = JsonContent.Create(payload);

            using var res = await _http.SendAsync(req, cancellationToken);
            var body = await res.Content.ReadAsStringAsync(cancellationToken);

            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("[asaas] erro ao criar payment: {Status} {Body}", (int)res.StatusCode, body);
                return new CreateInvoiceResult(false, null, null, null, null, null, "Falha ao gerar cobrança no provedor de pagamento.", body);
            }

            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);

            string? id = doc.RootElement.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            string? status = doc.RootElement.TryGetProperty("status", out var stEl) ? stEl.GetString() : null;
            string? invoiceUrl = doc.RootElement.TryGetProperty("invoiceUrl", out var invUrlEl) ? invUrlEl.GetString() : null;
            string? bankSlipUrl = doc.RootElement.TryGetProperty("bankSlipUrl", out var boletoEl) ? boletoEl.GetString() : null;

            // Pix payload may not be available for UNDEFINED. We'll fetch it lazily in GetInvoicePaymentLinksAsync.
            return new CreateInvoiceResult(true, id, invoiceUrl, bankSlipUrl, null, status, null, body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[asaas] exception criando payment");
            return new CreateInvoiceResult(false, null, null, null, null, null, "Erro ao gerar cobrança no provedor de pagamento.", null);
        }
    }

    public async Task<GetInvoicePaymentLinksResult> GetInvoicePaymentLinksAsync(GetInvoicePaymentLinksRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(GetApiKey()))
        {
            return new GetInvoicePaymentLinksResult(false, null, null, null, null, "Asaas ApiKey não configurada.", null);
        }

        try
        {
            string? invoiceUrl = null;
            string? bankSlipUrl = null;
            string? status = null;
            string? pixPayload = null;
            string? paymentJson = null;

            // 1) Fetch payment details
            using (var req = CreateRequest(HttpMethod.Get, $"/v3/payments/{request.ProviderInvoiceId}"))
            using (var res = await _http.SendAsync(req, cancellationToken))
            {
                paymentJson = await res.Content.ReadAsStringAsync(cancellationToken);
                if (!res.IsSuccessStatusCode)
                {
                    _logger.LogWarning("[asaas] erro ao buscar payment: {Status} {Body}", (int)res.StatusCode, paymentJson);
                    return new GetInvoicePaymentLinksResult(false, null, null, null, null, "Falha ao consultar cobrança no provedor de pagamento.", paymentJson);
                }

                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(paymentJson) ? "{}" : paymentJson);
                invoiceUrl = doc.RootElement.TryGetProperty("invoiceUrl", out var invUrlEl) ? invUrlEl.GetString() : null;
                bankSlipUrl = doc.RootElement.TryGetProperty("bankSlipUrl", out var boletoEl) ? boletoEl.GetString() : null;
                status = doc.RootElement.TryGetProperty("status", out var stEl) ? stEl.GetString() : null;
            }

            // 2) Fetch pix QRCode (best-effort)
            try
            {
                using var req2 = CreateRequest(HttpMethod.Get, $"/v3/payments/{request.ProviderInvoiceId}/pixQrCode");
                using var res2 = await _http.SendAsync(req2, cancellationToken);
                var pixJson = await res2.Content.ReadAsStringAsync(cancellationToken);
                if (res2.IsSuccessStatusCode)
                {
                    using var doc2 = JsonDocument.Parse(string.IsNullOrWhiteSpace(pixJson) ? "{}" : pixJson);
                    pixPayload = doc2.RootElement.TryGetProperty("payload", out var pEl) ? pEl.GetString() : null;
                }
            }
            catch
            {
                // ignore pix endpoint failures
            }

            return new GetInvoicePaymentLinksResult(true, invoiceUrl, bankSlipUrl, pixPayload, status, null, paymentJson);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[asaas] exception buscando links de pagamento");
            return new GetInvoicePaymentLinksResult(false, null, null, null, null, "Erro ao consultar cobrança no provedor de pagamento.", null);
        }
    }

    public async Task<GetInvoiceStatusResult> GetInvoiceStatusAsync(GetInvoiceStatusRequest request, CancellationToken cancellationToken)
    {
        var links = await GetInvoicePaymentLinksAsync(new GetInvoicePaymentLinksRequest(request.TenantId, request.ProviderInvoiceId), cancellationToken);
        if (!links.Success)
        {
            return new GetInvoiceStatusResult(false, null, null, links.ErrorMessage, links.ProviderPayloadJson);
        }

        return new GetInvoiceStatusResult(true, links.ProviderStatus, null, null, links.ProviderPayloadJson);
    }

    public Task<ParseWebhookResult> ParseWebhookAsync(ParseWebhookRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.BodyJson))
        {
            return Task.FromResult(new ParseWebhookResult(false, null, null, null, null, null, null, null, "Corpo do webhook vazio."));
        }

        try
        {
            using var doc = JsonDocument.Parse(request.BodyJson);
            var root = doc.RootElement;

            var eventName = root.TryGetProperty("event", out var evProp) ? evProp.GetString() : null;
            var eventId = root.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;

            string? paymentId = null;
            string? status = null;
            decimal? amount = null;
            DateTimeOffset? paidAt = null;

            if (root.TryGetProperty("payment", out var paymentProp))
            {
                if (paymentProp.TryGetProperty("id", out var payIdProp)) paymentId = payIdProp.GetString();
                if (paymentProp.TryGetProperty("status", out var stProp)) status = stProp.GetString();
                if (paymentProp.TryGetProperty("value", out var valProp) && valProp.TryGetDecimal(out var val)) amount = val;
                if (paymentProp.TryGetProperty("paymentDate", out var pDateProp) && DateTimeOffset.TryParse(pDateProp.GetString(), out var pDate)) paidAt = pDate;
                if (paymentProp.TryGetProperty("clientPaymentDate", out var cpDateProp) && paidAt == null && DateTimeOffset.TryParse(cpDateProp.GetString(), out var cpDate)) paidAt = cpDate;
            }

            eventId ??= $"asaas_{paymentId}_{eventName}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            return Task.FromResult(new ParseWebhookResult(
                Success: true,
                EventId: eventId,
                EventType: eventName,
                ProviderInvoiceId: paymentId,
                ProviderPaymentId: paymentId,
                Status: status,
                PaidAt: paidAt,
                Amount: amount,
                ErrorMessage: null));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[asaas] falha ao fazer parse do webhook");
            return Task.FromResult(new ParseWebhookResult(false, null, null, null, null, null, null, null, $"Erro no parse do webhook: {ex.Message}"));
        }
    }
}
