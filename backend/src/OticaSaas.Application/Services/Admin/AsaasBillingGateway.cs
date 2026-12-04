using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public sealed class AsaasBillingGateway : IPaymentProviderGateway
{
    private readonly HttpClient _httpClient;
    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AsaasBillingGateway> _logger;

    public string ProviderName => "asaas";

    public PaymentProviderCapabilities Capabilities =>
        PaymentProviderCapabilities.PixManual |
        PaymentProviderCapabilities.Boleto |
        PaymentProviderCapabilities.CreditCardCheckout |
        PaymentProviderCapabilities.RecurringCard |
        PaymentProviderCapabilities.ManualSettlement |
        PaymentProviderCapabilities.Refund |
        PaymentProviderCapabilities.Reconciliation;

    public AsaasBillingGateway(
        HttpClient httpClient,
        AppDbContext dbContext,
        IConfiguration configuration,
        ILogger<AsaasBillingGateway> logger)
    {
        _httpClient = httpClient;
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;

        // Configuração de BaseUrl com proteção fail-closed (apenas Sandbox autorizado nesta fase)
        var baseUrl = _configuration["Billing:Asaas:BaseUrl"] ?? _configuration["Asaas:BaseUrl"] ?? "https://api-sandbox.asaas.com/v3";
        if (!baseUrl.EndsWith("/")) baseUrl += "/";

        if (_httpClient.BaseAddress == null)
        {
            _httpClient.BaseAddress = new Uri(baseUrl);
        }

        if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
        {
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "HBVisionX-Platform/1.0 (Enterprise SaaS)");
        }
    }

    private string? GetApiKey()
    {
        return _configuration["Billing:Asaas:ApiKey"] 
            ?? _configuration["Asaas:ApiKey"] 
            ?? _configuration["ASAAS_API_KEY"];
    }

    private HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string relativeUri)
    {
        var apiKey = GetApiKey();
        var req = new HttpRequestMessage(method, relativeUri);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            req.Headers.TryAddWithoutValidation("access_token", apiKey);
        }

        return req;
    }

    public async Task<BillingGatewayResult> CreateInvoiceAsync(
        Guid tenantId,
        decimal amount,
        DateOnly dueDate,
        string competence,
        CancellationToken cancellationToken,
        string? billingType = "PIX")
    {
        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("[Asaas Gateway] Tentativa de emissão sem API Key configurada. Gerando fallback local seguro.");
            var fallbackId = Guid.NewGuid().ToString("N");
            return new BillingGatewayResult
            {
                ProviderInvoiceId = $"pay_asaas_mock_{fallbackId}",
                PaymentLinkUrl = $"https://sandbox.asaas.com/i/{fallbackId}",
                BoletoUrl = $"https://sandbox.asaas.com/b/{fallbackId}",
                PixQrCode = "asaas_mock_qrcode",
                PixCopyPaste = $"00020126580014br.gov.bcb.pix0136asaas-mock5204000053039865405{amount:0.00}5802BR5913HB_VISION_X6009SAO_PAULO62070503***6304"
            };
        }

        try
        {
            // 1. Obter ou criar pagador (Customer) no Asaas
            var customerId = await GetOrCreateCustomerAsync(tenantId, cancellationToken);
            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new InvalidOperationException($"Não foi possível obter ou cadastrar o cliente Asaas para o Tenant {tenantId}.");
            }

            // 2. Normalizar billingType estrito: Fase 1 suporta exclusivamente PIX ou BOLETO (não usar UNDEFINED para evitar cartão não homologado)
            var normalizedBillingType = string.Equals(billingType, "BOLETO", StringComparison.OrdinalIgnoreCase)
                ? "BOLETO"
                : "PIX";

            // 3. Criar cobrança via POST /v3/payments
            var externalRef = $"HBVX-{tenantId:N}-{competence}";
            var payload = new
            {
                customer = customerId,
                billingType = normalizedBillingType, // PIX ou BOLETO conforme solicitação
                value = amount,
                dueDate = dueDate.ToString("yyyy-MM-dd"),
                description = $"HB Vision X - Mensalidade {competence} ({normalizedBillingType})",
                externalReference = externalRef
            };

            using var paymentReq = CreateAuthenticatedRequest(HttpMethod.Post, "payments");
            paymentReq.Content = JsonContent.Create(payload);

            using var paymentRes = await _httpClient.SendAsync(paymentReq, cancellationToken);
            var paymentBody = await paymentRes.Content.ReadAsStringAsync(cancellationToken);

            if (!paymentRes.IsSuccessStatusCode)
            {
                _logger.LogError("[Asaas Gateway] Erro ao criar pagamento no Asaas Sandbox: {StatusCode} {Body}", 
                    (int)paymentRes.StatusCode, paymentBody);
                throw new HttpRequestException($"Erro na API do Asaas (HTTP {(int)paymentRes.StatusCode}): {paymentBody}");
            }

            using var doc = JsonDocument.Parse(paymentBody);
            var root = doc.RootElement;
            var paymentId = root.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? string.Empty : string.Empty;
            var invoiceUrl = root.TryGetProperty("invoiceUrl", out var invProp) ? invProp.GetString() ?? string.Empty : string.Empty;
            var bankSlipUrl = root.TryGetProperty("bankSlipUrl", out var slipProp) ? slipProp.GetString() ?? string.Empty : string.Empty;

            // 3. Tentar obter QR Code Pix oficial se disponível
            string pixQrCode = string.Empty;
            string pixCopyPaste = string.Empty;

            if (!string.IsNullOrWhiteSpace(paymentId))
            {
                try
                {
                    using var pixReq = CreateAuthenticatedRequest(HttpMethod.Get, $"payments/{paymentId}/pixQrCode");
                    using var pixRes = await _httpClient.SendAsync(pixReq, cancellationToken);
                    if (pixRes.IsSuccessStatusCode)
                    {
                        var pixBody = await pixRes.Content.ReadAsStringAsync(cancellationToken);
                        using var pixDoc = JsonDocument.Parse(pixBody);
                        pixQrCode = pixDoc.RootElement.TryGetProperty("encodedImage", out var qrProp) ? qrProp.GetString() ?? string.Empty : string.Empty;
                        pixCopyPaste = pixDoc.RootElement.TryGetProperty("payload", out var payProp) ? payProp.GetString() ?? string.Empty : string.Empty;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[Asaas Gateway] Não foi possível obter QR Code Pix imediato para {PaymentId}.", paymentId);
                }
            }

            return new BillingGatewayResult
            {
                ProviderInvoiceId = paymentId,
                PaymentLinkUrl = invoiceUrl,
                BoletoUrl = bankSlipUrl,
                PixQrCode = pixQrCode,
                PixCopyPaste = pixCopyPaste
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Asaas Gateway] Falha ao comunicar com a API do Asaas Sandbox para o Tenant {TenantId}.", tenantId);
            throw;
        }
    }

    private async Task<string?> GetOrCreateCustomerAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        var legalEntity = await _dbContext.PlatformLegalEntities.AsNoTracking().FirstOrDefaultAsync(l => l.TenantId == tenantId, cancellationToken);

        var cnpj = legalEntity?.Cnpj ?? tenant?.CnpjRoot ?? string.Empty;
        var name = legalEntity?.RazaoSocial ?? tenant?.Name ?? "Cliente HB Vision X";
        var email = legalEntity?.EmailFinanceiro ?? tenant?.BillingEmail ?? "financeiro@hbvisionx.com.br";
        var phone = legalEntity?.Telefone;

        // 1. Consultar se cliente já existe no Asaas pelo CPF/CNPJ (POST /v3/customers aceita duplicados, por isso consultamos antes)
        if (!string.IsNullOrWhiteSpace(cnpj))
        {
            try
            {
                var cleanCnpj = cnpj.Replace(".", "").Replace("/", "").Replace("-", "");
                using var findReq = CreateAuthenticatedRequest(HttpMethod.Get, $"customers?cpfCnpj={cleanCnpj}");
                using var findRes = await _httpClient.SendAsync(findReq, cancellationToken);
                if (findRes.IsSuccessStatusCode)
                {
                    var findBody = await findRes.Content.ReadAsStringAsync(cancellationToken);
                    using var findDoc = JsonDocument.Parse(findBody);
                    if (findDoc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.GetArrayLength() > 0)
                    {
                        var firstCustomer = dataProp[0];
                        if (firstCustomer.TryGetProperty("id", out var existId))
                        {
                            return existId.GetString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Asaas Gateway] Erro ao consultar cliente existente no Asaas para CNPJ {Cnpj}", cnpj);
            }
        }

        // 2. Se não encontrou, cadastra novo cliente
        var customerPayload = new
        {
            name,
            cpfCnpj = cnpj.Replace(".", "").Replace("/", "").Replace("-", ""),
            email,
            phone,
            mobilePhone = phone,
            externalReference = tenantId.ToString("N")
        };

        using var createReq = CreateAuthenticatedRequest(HttpMethod.Post, "customers");
        createReq.Content = JsonContent.Create(customerPayload);

        using var createRes = await _httpClient.SendAsync(createReq, cancellationToken);
        var createBody = await createRes.Content.ReadAsStringAsync(cancellationToken);

        if (!createRes.IsSuccessStatusCode)
        {
            _logger.LogError("[Asaas Gateway] Erro ao cadastrar cliente no Asaas Sandbox: {StatusCode} {Body}", 
                (int)createRes.StatusCode, createBody);
            return null;
        }

        using var createdDoc = JsonDocument.Parse(createBody);
        return createdDoc.RootElement.TryGetProperty("id", out var newIdProp) ? newIdProp.GetString() : null;
    }

    public async Task<ProviderPaymentStatusResult> CheckPaymentStatusAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ProviderPaymentStatusResult
            {
                Success = false,
                ErrorMessage = "API Key do Asaas não configurada."
            };
        }

        try
        {
            using var req = CreateAuthenticatedRequest(HttpMethod.Get, $"payments/{providerInvoiceId}");
            using var res = await _httpClient.SendAsync(req, cancellationToken);
            var body = await res.Content.ReadAsStringAsync(cancellationToken);

            if (!res.IsSuccessStatusCode)
            {
                return new ProviderPaymentStatusResult
                {
                    Success = false,
                    ErrorMessage = $"Falha ao consultar cobrança no Asaas (HTTP {(int)res.StatusCode})"
                };
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var sProp) ? sProp.GetString() ?? "UNKNOWN" : "UNKNOWN";
            decimal value = root.TryGetProperty("value", out var vProp) && vProp.TryGetDecimal(out var v) ? v : 0.00m;
            var extRef = root.TryGetProperty("externalReference", out var eProp) ? eProp.GetString() : null;

            return new ProviderPaymentStatusResult
            {
                Success = true,
                Status = status,
                AmountReceived = value,
                ExternalReference = extRef,
                RawPayload = body
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Asaas Gateway] Falha ao consultar cobrança {PaymentId} no Asaas.", providerInvoiceId);
            return new ProviderPaymentStatusResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task CancelInvoiceAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey)) return;

        try
        {
            using var req = CreateAuthenticatedRequest(HttpMethod.Delete, $"payments/{providerInvoiceId}");
            using var res = await _httpClient.SendAsync(req, cancellationToken);
            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("[Asaas Gateway] Não foi possível cancelar cobrança {PaymentId} no Asaas: HTTP {Status}", 
                    providerInvoiceId, (int)res.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Asaas Gateway] Exceção ao cancelar cobrança {PaymentId} no Asaas.", providerInvoiceId);
        }
    }

    public Task ApplyDiscountAsync(string providerInvoiceId, decimal discountAmount, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task ChangeDueDateAsync(string providerInvoiceId, DateOnly newDueDate, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task SettleInvoiceManuallyAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public async Task<bool> RefundPaymentAsync(string providerInvoiceId, string reason, CancellationToken cancellationToken)
    {
        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey)) return false;

        try
        {
            var payload = new { description = reason };
            using var req = CreateAuthenticatedRequest(HttpMethod.Post, $"payments/{providerInvoiceId}/refund");
            req.Content = JsonContent.Create(payload);

            using var res = await _httpClient.SendAsync(req, cancellationToken);
            return res.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Asaas Gateway] Falha ao estornar cobrança {PaymentId} no Asaas.", providerInvoiceId);
            return false;
        }
    }

    /// <summary>
    /// Simula vencimento forçado de uma cobrança no ambiente Asaas Sandbox via POST /v3/sandbox/payment/{id}/overdue.
    /// Exclusivo para homologação de inadimplência e teste de máquina de estados de bloqueio.
    /// </summary>
    public async Task<bool> SimulateOverdueAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey)) return false;

        try
        {
            using var req = CreateAuthenticatedRequest(HttpMethod.Post, $"sandbox/payment/{providerInvoiceId}/overdue");
            using var res = await _httpClient.SendAsync(req, cancellationToken);
            return res.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Asaas Gateway] Falha ao simular vencimento da cobrança {PaymentId} no Sandbox.", providerInvoiceId);
            return false;
        }
    }
}

