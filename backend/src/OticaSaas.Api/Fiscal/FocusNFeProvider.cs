using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Fiscal;

public sealed class FocusNFeProvider : IFiscalProvider
{
    private readonly HttpClient _http;
    private readonly ILogger<FocusNFeProvider> _logger;
    private readonly AppDbContext _db;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _environment;

    public FocusNFeProvider(HttpClient http, ILogger<FocusNFeProvider> logger, AppDbContext db, string baseUrl, string apiKey, string environment)
    {
        _http = http;
        _logger = logger;
        _db = db;
        _baseUrl = baseUrl.TrimEnd('/');
        _apiKey = apiKey;
        _environment = environment;
    }

    public async Task<IssueFiscalDocumentResult> IssueNfceAsync(Guid fiscalDocumentId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_baseUrl))
            return new IssueFiscalDocumentResult(false, "failed", "FocusNFe BaseUrl não configurada.", null, null, null, null, null, null);

        if (string.IsNullOrWhiteSpace(_apiKey))
            return new IssueFiscalDocumentResult(false, "failed", "FocusNFe ApiKey não configurada.", null, null, null, null, null, null);

        // load doc + sale + items
        var doc = await _db.FiscalDocuments
            .FirstOrDefaultAsync(x => x.Id == fiscalDocumentId && x.DeletedAt == null, cancellationToken);
        if (doc is null)
            return new IssueFiscalDocumentResult(false, "failed", "Documento fiscal não encontrado.", null, null, null, null, null, null);

        if (!doc.Series.HasValue || !doc.Number.HasValue)
            return new IssueFiscalDocumentResult(false, "failed", "Número e série da NFC-e não foram gerados antes do envio.", null, null, "preflight:SERIES_NUMBER_MISSING", "Número e série ausentes", null, null);

        if (doc.SaleId is null)
            return new IssueFiscalDocumentResult(false, "failed", "Documento fiscal sem venda vinculada.", null, null, null, null, null, null);

        var sale = await _db.Sales
            .AsNoTracking()
            .Include(x => x.Items)
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == doc.SaleId.Value && x.TenantId == doc.TenantId && x.DeletedAt == null, cancellationToken);

        if (sale is null)
            return new IssueFiscalDocumentResult(false, "failed", "Venda não encontrada.", null, null, null, null, null, null);

        if (!string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
            return new IssueFiscalDocumentResult(false, "failed", "Venda não está finalizada.", null, null, null, null, null, null);

        var payments = await _db.SalePayments
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.SaleId == sale.Id)
            .ToListAsync(cancellationToken);

        var settings = await _db.FiscalCompanySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == doc.TenantId && x.BranchId == doc.BranchId && x.DeletedAt == null, cancellationToken);

        if (settings is null)
            return new IssueFiscalDocumentResult(false, "failed", "Configuração fiscal da empresa ausente para esta filial.", null, null, null, null, null, null);

        var productIds = sale.Items.Where(i => i.ProductId.HasValue).Select(i => i.ProductId!.Value).Distinct().ToList();
        var fiscalProfiles = await _db.ProductFiscalProfiles
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.DeletedAt == null && productIds.Contains(x.ProductId))
            .ToListAsync(cancellationToken);

        var branch = await _db.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == doc.BranchId && x.TenantId == doc.TenantId && x.DeletedAt == null, cancellationToken);

        // build payload: enrich emitente fields.
        var addr = TryParseBranchAddress(branch?.Address);
        if (string.IsNullOrWhiteSpace(settings.Ie))
            return new IssueFiscalDocumentResult(false, "failed", "Configuração fiscal: IE do emitente não informada.", null, null, null, "IE ausente", null, null);

        if (addr is null)
            return new IssueFiscalDocumentResult(false, "failed", "Filial sem endereço cadastrado (Branch.Address).", null, null, null, "Endereço ausente", null, null);

        if (string.IsNullOrWhiteSpace(addr.Logradouro) || string.IsNullOrWhiteSpace(addr.Numero) || string.IsNullOrWhiteSpace(addr.Bairro) || string.IsNullOrWhiteSpace(addr.Cep))
            return new IssueFiscalDocumentResult(false, "failed", "Endereço da filial incompleto (logradouro/numero/bairro/cep).", null, null, null, "Endereço incompleto", null, null);

        var nfce = new Dictionary<string, object?>
        {
            ["cnpj_emitente"] = settings.Cnpj,
            ["nome_emitente"] = settings.RazaoSocial,
            ["nome_fantasia_emitente"] = settings.NomeFantasia ?? settings.RazaoSocial,
            ["numero"] = doc.Number.Value.ToString(),
            ["serie"] = doc.Series.Value.ToString(),
            ["logradouro_emitente"] = addr.Logradouro,
            ["numero_emitente"] = addr.Numero,
            ["bairro_emitente"] = addr.Bairro,
            ["cep_emitente"] = addr.Cep,
            ["complemento_emitente"] = addr.Complemento,
            ["inscricao_estadual_emitente"] = settings.Ie,
            ["uf_emitente"] = settings.Uf,
            ["municipio_emitente"] = settings.CidadeCodigoIbge,
            ["data_emissao"] = (sale.SoldAt ?? DateTimeOffset.UtcNow).ToString("O"),
            ["natureza_operacao"] = "Venda ao Consumidor",
            ["tipo_documento"] = "1",
            ["presenca_comprador"] = "1",
            ["finalidade_emissao"] = "1",
            ["modalidade_frete"] = "9",
            ["forma_pagamento"] = "0",
            ["valor_produtos"] = (sale.SubtotalAmount).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            ["valor_desconto"] = (sale.DiscountAmount).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            ["valor_total"] = (sale.TotalAmount).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
        };

        if (!string.IsNullOrWhiteSpace(settings.CscToken))
        {
            nfce["csc"] = settings.CscToken;
        }

        if (!string.IsNullOrWhiteSpace(settings.CscId))
        {
            nfce["id_token"] = settings.CscId;
        }

        // Destinatário (opcional em NFC-e). Só envia se tiver cliente + documento válido.
        if (sale.Customer is not null)
        {
            var docDigits = OnlyDigits(sale.Customer.Cpf);
            if (!string.IsNullOrWhiteSpace(docDigits))
            {
                if (docDigits.Length == 11)
                {
                    nfce["cpf_destinatario"] = docDigits;
                }
                else if (docDigits.Length == 14)
                {
                    nfce["cnpj_destinatario"] = docDigits;
                }
                else
                {
                    return new IssueFiscalDocumentResult(
                        false,
                        "rejected",
                        "Documento do cliente inválido (CPF/CNPJ deve ter 11 ou 14 dígitos).",
                        null,
                        null,
                        "",
                        "Documento do cliente inválido",
                        null,
                        null);
                }

                if (!string.IsNullOrWhiteSpace(sale.Customer.Name))
                    nfce["nome_destinatario"] = sale.Customer.Name;

                var email = sale.Customer.Email?.Trim();
                if (!string.IsNullOrWhiteSpace(email))
                    nfce["email_destinatario"] = email;
            }
        }

        var itens = new List<Dictionary<string, object?>>();
        var itemNumber = 1;
        foreach (var it in sale.Items.OrderBy(x => x.CreatedAt))
        {
            if (!it.ProductId.HasValue) continue;
            var profile = fiscalProfiles.FirstOrDefault(p => p.ProductId == it.ProductId.Value);
            if (profile is null || string.IsNullOrWhiteSpace(profile.Ncm) || string.IsNullOrWhiteSpace(profile.CfopSaidaInterna))
            {
                return new IssueFiscalDocumentResult(false, "rejected", "Produto sem NCM/CFOP no cadastro fiscal.", null, null, "", "Produto sem NCM/CFOP", null, null);
            }

            var qty = it.Quantity;
            var unitPrice = it.UnitPrice;
            var gross = qty * unitPrice;

            itens.Add(new Dictionary<string, object?>
            {
                ["numero_item"] = itemNumber.ToString(),
                ["codigo_produto"] = it.ProductId.Value.ToString(),
                ["descricao"] = it.Description,
                ["codigo_ncm"] = profile.Ncm,
                ["cfop"] = profile.CfopSaidaInterna,
                ["valor_desconto"] = 0m.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["icms_origem"] = "0",
                ["icms_situacao_tributaria"] = "400",
                ["unidade_comercial"] = "UN",
                ["unidade_tributavel"] = "UN",
                ["quantidade_comercial"] = qty.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
                ["quantidade_tributavel"] = qty.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
                ["valor_unitario_comercial"] = unitPrice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["valor_unitario_tributavel"] = unitPrice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["valor_bruto"] = gross.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            });

            itemNumber++;
        }
        nfce["items"] = itens;

        var formas = new List<Dictionary<string, object?>>();
        foreach (var p in payments)
        {
            var (code, tipoIntegracao, known) = MapPaymentMethodToFocus(p.Method, p.Notes, p.ProviderRef);
            if (!known)
            {
                _logger.LogWarning("[FocusNFe] método de pagamento desconhecido method={Method} sale={SaleId} - usando fallback 99", p.Method, sale.Id);
            }

            var item = new Dictionary<string, object?>
            {
                ["forma_pagamento"] = code,
                ["valor_pagamento"] = p.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["troco"] = "0"
            };

            if (!string.IsNullOrWhiteSpace(tipoIntegracao))
                item["tipo_integracao"] = tipoIntegracao;

            formas.Add(item);
        }
        nfce["formas_pagamento"] = formas;

        var requestJson = JsonSerializer.Serialize(nfce);
        var requestJsonLogged = JsonSerializer.Serialize(MaskSensitiveForLog(nfce));

        // Emit
        var emitUrl = $"{_baseUrl}/v2/nfce?ref={fiscalDocumentId:D}&completa=1";
        var emitRes = await SendAsync(HttpMethod.Post, emitUrl, requestJson, cancellationToken);
        await SaveLogAsync(doc, "issue_nfce", requestJsonLogged, emitRes.Body, (int)emitRes.StatusCode, emitRes.Success, emitRes.ErrorMessage, cancellationToken);

        if (!emitRes.Success)
        {
            return new IssueFiscalDocumentResult(false, "failed", emitRes.ErrorMessage ?? "Falha ao emitir NFC-e", null, null, null, emitRes.Body, null, null);
        }

        // Consult for final fields (poll short because Focus can be async)
        var consultUrl = $"{_baseUrl}/v2/nfce/{fiscalDocumentId:D}?completa=1";
        var (consultRes, focus) = await PollConsultAsync(doc, consultUrl, cancellationToken);
        if (!consultRes.Success)
            return new IssueFiscalDocumentResult(false, "failed", consultRes.ErrorMessage ?? "Falha ao consultar NFC-e", null, null, null, consultRes.Body, null, null);

        var status = GetString(focus, "status") ?? "";
        var chave = GetString(focus, "chave_nfe") ?? GetString(focus, "chave") ?? GetString(focus, "access_key");
        var protocolo = GetString(focus, "protocolo") ?? GetString(focus, "numero_protocolo");
        var statusSefaz = GetString(focus, "status_sefaz");
        var msgSefaz = GetString(focus, "mensagem_sefaz");
        var xmlUrl = GetString(focus, "caminho_xml_nota_fiscal");
        var danfeUrl = GetString(focus, "caminho_danfe");

        byte[]? xmlBytes = null;
        byte[]? danfeBytes = null;

        if (!string.IsNullOrWhiteSpace(xmlUrl))
        {
            var dl = await DownloadAsync(xmlUrl, cancellationToken);
            await SaveLogAsync(doc, "download_xml", null, dl.Body, (int)dl.StatusCode, dl.Success, dl.ErrorMessage, cancellationToken);
            if (dl.Success) xmlBytes = dl.Bytes;
        }
        if (!string.IsNullOrWhiteSpace(danfeUrl))
        {
            var dl = await DownloadAsync(danfeUrl, cancellationToken);
            await SaveLogAsync(doc, "download_danfe", null, dl.Body, (int)dl.StatusCode, dl.Success, dl.ErrorMessage, cancellationToken);
            if (dl.Success) danfeBytes = dl.Bytes;
        }

        // Map status
        var normalized = status.Trim().ToLowerInvariant();
        if (normalized.Contains("process") || normalized.Contains("fila") || normalized.Contains("autorizacao") || normalized.Contains("envi") || normalized.Contains("pending"))
        {
            // Still processing (after poll timeout)
            return new IssueFiscalDocumentResult(false, "failed", msgSefaz ?? ("Processando: " + status), chave, protocolo, statusSefaz, msgSefaz ?? status, null, null);
        }
        if (normalized.Contains("autoriz"))
        {
            return new IssueFiscalDocumentResult(true, "authorized", "Autorizada", chave, protocolo, statusSefaz, msgSefaz,
                xmlBytes is not null ? Encoding.UTF8.GetString(xmlBytes) : null,
                danfeBytes);
        }

        if (normalized.Contains("rejeit") || normalized.Contains("deneg"))
        {
            return new IssueFiscalDocumentResult(false, "rejected", msgSefaz ?? "Rejeitada", chave, protocolo, statusSefaz, msgSefaz, null, null);
        }

        return new IssueFiscalDocumentResult(false, "failed", msgSefaz ?? ("Status Focus: " + status), chave, protocolo, statusSefaz, msgSefaz, null, null);
    }

    private async Task SaveLogAsync(FiscalDocument doc, string operation, string? requestJson, string? responseJson, int? httpStatus, bool success, string? errorMessage, CancellationToken ct)
    {
        _db.FiscalProviderLogs.Add(new FiscalProviderLog
        {
            Id = Guid.NewGuid(),
            TenantId = doc.TenantId,
            BranchId = doc.BranchId,
            FiscalDocumentId = doc.Id,
            Provider = "focusnfe",
            Environment = _environment,
            Operation = operation,
            RequestJson = requestJson,
            ResponseJson = responseJson,
            HttpStatus = httpStatus,
            Success = success,
            ErrorMessage = errorMessage,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });

        await _db.SaveChangesAsync(ct);
    }

    private async Task<(bool Success, System.Net.HttpStatusCode StatusCode, string? Body, string? ErrorMessage)> SendAsync(HttpMethod method, string url, string? jsonBody, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(_apiKey + ":")));
        if (jsonBody is not null)
        {
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        }

        var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            return (false, res.StatusCode, body, $"HTTP {(int)res.StatusCode} - {body}");
        }

        return (true, res.StatusCode, body, null);
    }

    private async Task<(bool Success, System.Net.HttpStatusCode StatusCode, string? Body, byte[]? Bytes, string? ErrorMessage)> DownloadAsync(string url, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(_apiKey + ":")));
        var res = await _http.SendAsync(req, ct);
        var bytes = await res.Content.ReadAsByteArrayAsync(ct);
        var body = bytes.Length <= 1024 * 128 ? Encoding.UTF8.GetString(bytes) : $"<binary:{bytes.Length}>";
        if (!res.IsSuccessStatusCode)
        {
            return (false, res.StatusCode, body, null, $"HTTP {(int)res.StatusCode} - {body}");
        }
        return (true, res.StatusCode, body, bytes, null);
    }

    private static Dictionary<string, object?> ParseJson(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return new Dictionary<string, object?>();
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return new Dictionary<string, object?>();
            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                dict[p.Name] = p.Value.ValueKind switch
                {
                    JsonValueKind.String => p.Value.GetString(),
                    JsonValueKind.Number => p.Value.GetRawText(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => p.Value.GetRawText()
                };
            }
            return dict;
        }
        catch
        {
            return new Dictionary<string, object?>();
        }
    }

    private static string? GetString(Dictionary<string, object?> dict, string key)
    {
        if (dict.TryGetValue(key, out var v))
        {
            return v?.ToString();
        }
        return null;
    }

    private static string OnlyDigits(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var sb = new StringBuilder(raw.Length);
        foreach (var c in raw)
        {
            if (char.IsDigit(c)) sb.Append(c);
        }
        return sb.ToString();
    }

    private static (string FormaPagamento, string? TipoIntegracao, bool Known) MapPaymentMethodToFocus(string? method, string? notes, string? providerRef)
    {
        var m = (method ?? "").Trim().ToLowerInvariant();

        // NFC-e tPag codes (Focus expects these in string form)
        // 01 dinheiro, 03 cartão crédito, 04 cartão débito, 15 boleto, 17 pix, 18 transferência, 99 outros
        return m switch
        {
            "cash" => ("1", null, true),
            "pix" => ("17", null, true),
            "transfer" => ("18", null, true),
            "boleto" => ("15", null, true),

            // Our domain currently normalizes credit/debit to "card".
            // Default to credit (03) and set non-integrated (2) unless future TEF signal is added.
            "card" => (DetectCardCode(notes, providerRef), "2", true),

            "other" => ("99", null, true),
            _ => ("99", null, false)
        };
    }

    private static string DetectCardCode(string? notes, string? providerRef)
    {
        var hint = ((notes ?? "") + " " + (providerRef ?? "")).Trim().ToLowerInvariant();
        if (hint.Contains("debit") || hint.Contains("débito") || hint.Contains("debito")) return "4";
        if (hint.Contains("credit") || hint.Contains("crédito") || hint.Contains("credito")) return "3";
        return "3";
    }

    private static Dictionary<string, object?> MaskSensitiveForLog(Dictionary<string, object?> payload)
    {
        // Shallow clone + mask known sensitive keys.
        var clone = new Dictionary<string, object?>(payload, StringComparer.OrdinalIgnoreCase);

        Mask(clone, "cpf_destinatario");
        Mask(clone, "cnpj_destinatario");
        Mask(clone, "email_destinatario");
        Mask(clone, "csc");
        Mask(clone, "id_token");

        return clone;
    }

    private static void Mask(Dictionary<string, object?> dict, string key)
    {
        if (!dict.TryGetValue(key, out var v) || v is null) return;
        var s = v.ToString() ?? "";
        if (string.IsNullOrWhiteSpace(s)) return;

        var digits = OnlyDigits(s);
        if (!string.IsNullOrWhiteSpace(digits) && digits.Length >= 4)
        {
            dict[key] = $"***{digits[^4..]}";
            return;
        }

        dict[key] = "***";
    }

    private async Task<((bool Success, System.Net.HttpStatusCode StatusCode, string? Body, string? ErrorMessage) Res, Dictionary<string, object?> Json)> PollConsultAsync(
        FiscalDocument doc,
        string consultUrl,
        CancellationToken ct)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(20);
        var attempt = 0;

        while (true)
        {
            var res = await SendAsync(HttpMethod.Get, consultUrl, null, ct);
            await SaveLogAsync(doc, "consult_nfce", null, res.Body, (int)res.StatusCode, res.Success, res.ErrorMessage, ct);
            if (!res.Success)
                return (res, ParseJson(res.Body));

            var json = ParseJson(res.Body);
            var status = (GetString(json, "status") ?? "").Trim().ToLowerInvariant();
            if (status.Contains("autoriz") || status.Contains("rejeit") || status.Contains("deneg"))
                return (res, json);

            if (DateTimeOffset.UtcNow >= deadline)
                return (res, json);

            attempt++;
            var delayMs = Math.Min(2000, 400 + (attempt * 200));
            await Task.Delay(delayMs, ct);
        }
    }

    private static BranchAddress? TryParseBranchAddress(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        // Branch.Address is stored as string; when it's JSON we can parse.
        // We keep it best-effort and validate required fields above.
        try
        {
            var addr = JsonSerializer.Deserialize<BranchAddress>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            return addr;
        }
        catch
        {
            return null;
        }
    }

    private sealed class BranchAddress
    {
        [JsonPropertyName("logradouro")]
        public string? Logradouro { get; set; }

        [JsonPropertyName("numero")]
        public string? Numero { get; set; }

        [JsonPropertyName("bairro")]
        public string? Bairro { get; set; }

        [JsonPropertyName("cep")]
        public string? Cep { get; set; }

        [JsonPropertyName("complemento")]
        public string? Complemento { get; set; }
    }
}
