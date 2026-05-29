using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text;
using System.Text.Json;

namespace OticaSaas.Api.Fiscal;

public sealed class FiscalPreflightValidator
{
    private readonly AppDbContext _db;

    public FiscalPreflightValidator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<FiscalPreflightError?> ValidateIssueNfceAsync(FiscalDocument doc, CancellationToken ct)
    {
        if (doc.SaleId is null)
        {
            return new FiscalPreflightError("DOC_NO_SALE", "fiscal_document.sale_id", "Documento fiscal não está vinculado a uma venda.", "Reinicie a emissão fiscal pela venda.", FiscalPreflightCategory.Provider);
        }

        var sale = await _db.Sales
            .AsNoTracking()
            .Include(x => x.Items)
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == doc.SaleId.Value && x.TenantId == doc.TenantId && x.DeletedAt == null, ct);

        if (sale is null)
            return new FiscalPreflightError("SALE_NOT_FOUND", "sale", "Venda não encontrada.", "Recarregue o PDV e tente novamente.", FiscalPreflightCategory.Provider);

        if (!string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
            return new FiscalPreflightError("SALE_NOT_COMPLETED", "sale.status", "A venda ainda não está finalizada.", "Finalize a venda antes de emitir a NFC-e.", FiscalPreflightCategory.Provider);

        var settings = await _db.FiscalCompanySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == doc.TenantId && x.BranchId == doc.BranchId && x.DeletedAt == null, ct);

        if (settings is null)
            return new FiscalPreflightError("EMIT_SETTINGS_MISSING", "fiscal_company_settings", "Configuração fiscal do emitente não cadastrada para esta filial.", "Cadastre a configuração fiscal da empresa.", FiscalPreflightCategory.Emitente);

        if (string.IsNullOrWhiteSpace(OnlyDigits(settings.Cnpj)) || OnlyDigits(settings.Cnpj).Length != 14)
            return new FiscalPreflightError("EMIT_CNPJ_INVALID", "fiscal_company_settings.cnpj", "CNPJ do emitente inválido.", "Corrija o CNPJ do emitente.", FiscalPreflightCategory.Emitente);

        if (string.IsNullOrWhiteSpace(settings.Ie))
            return new FiscalPreflightError("EMIT_IE_MISSING", "fiscal_company_settings.ie", "IE do emitente não informada.", "Preencha a IE do emitente.", FiscalPreflightCategory.Emitente);

        // Endereço emitente (usa Branch.Address em JSON)
        var branch = await _db.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == doc.BranchId && x.TenantId == doc.TenantId && x.DeletedAt == null, ct);

        var addr = TryParseAddress(branch?.Address);
        if (addr is null)
            return new FiscalPreflightError("EMIT_ADDRESS_MISSING", "branch.address", "Endereço da filial não cadastrado.", "Cadastre o endereço da filial.", FiscalPreflightCategory.Emitente);

        if (string.IsNullOrWhiteSpace(addr.Logradouro) || string.IsNullOrWhiteSpace(addr.Numero) || string.IsNullOrWhiteSpace(addr.Bairro) || string.IsNullOrWhiteSpace(addr.Cep))
            return new FiscalPreflightError("EMIT_ADDRESS_INCOMPLETE", "branch.address", "Endereço da filial incompleto (logradouro/numero/bairro/cep).", "Complete o endereço da filial.", FiscalPreflightCategory.Emitente);

        // Série NFC-e
        var env = string.IsNullOrWhiteSpace(doc.Environment) ? "homologation" : doc.Environment.Trim().ToLowerInvariant();
        var series = await _db.FiscalSeries
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.BranchId == doc.BranchId && x.DeletedAt == null)
            .Where(x => x.Model == doc.Model && x.Environment == env && x.Status == "active")
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct);

        if (series is null)
            return new FiscalPreflightError("SERIES_MISSING", "fiscal_series", "Série fiscal NFC-e não cadastrada para este ambiente.", "Cadastre a série fiscal NFC-e (modelo 65) para esta filial.", FiscalPreflightCategory.Serie);

        // Produtos
        if (sale.Items.Count == 0)
            return new FiscalPreflightError("ITEMS_EMPTY", "sale.items", "Venda sem itens.", "Adicione itens na venda.", FiscalPreflightCategory.Produto);

        var productIds = sale.Items.Where(i => i.ProductId.HasValue).Select(i => i.ProductId!.Value).Distinct().ToList();
        var profiles = await _db.ProductFiscalProfiles
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.DeletedAt == null && productIds.Contains(x.ProductId))
            .ToListAsync(ct);

        foreach (var it in sale.Items)
        {
            if (!it.ProductId.HasValue) continue;
            if (it.Quantity <= 0 || it.UnitPrice < 0)
                return new FiscalPreflightError("ITEM_PRICE_INVALID", "sale_item", "Item com quantidade/preço inválido.", "Corrija quantidade e preço do item.", FiscalPreflightCategory.Produto);

            var p = profiles.FirstOrDefault(x => x.ProductId == it.ProductId.Value);
            if (p is null || string.IsNullOrWhiteSpace(p.Ncm))
                return new FiscalPreflightError("PROD_NCM_MISSING", "product_fiscal_profile.ncm", "Produto sem NCM cadastrado.", "Corrija o cadastro fiscal do produto (NCM).", FiscalPreflightCategory.Produto);

            if (string.IsNullOrWhiteSpace(p.CfopSaidaInterna))
                return new FiscalPreflightError("PROD_CFOP_MISSING", "product_fiscal_profile.cfop_saida_interna", "Produto sem CFOP cadastrado.", "Corrija o cadastro fiscal do produto (CFOP).", FiscalPreflightCategory.Produto);
        }

        // Pagamentos
        var payments = await _db.SalePayments
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.SaleId == sale.Id)
            .ToListAsync(ct);

        var paid = payments.Sum(x => x.Amount);
        if (Math.Round(paid, 2) != Math.Round(sale.TotalAmount, 2))
        {
            return new FiscalPreflightError(
                "PAYMENT_TOTAL_MISMATCH",
                "sale_payments",
                "Total pago é diferente do total da venda.",
                "Revise as formas de pagamento e o total da venda.",
                FiscalPreflightCategory.Pagamento);
        }

        // Cliente / documento (opcional, mas se informado tem que ser válido)
        if (sale.Customer is not null)
        {
            var digits = OnlyDigits(sale.Customer.Cpf);
            if (!string.IsNullOrWhiteSpace(digits) && digits.Length is not (11 or 14))
            {
                return new FiscalPreflightError(
                    "CUSTOMER_DOC_INVALID",
                    "customer.cpf",
                    "CPF/CNPJ do cliente inválido (deve ter 11 ou 14 dígitos).",
                    "Corrija o CPF/CNPJ do cliente ou remova o documento.",
                    FiscalPreflightCategory.Cliente);
            }
        }

        // Provider config (best-effort): if branch explicitly set to Focus but missing apiKey/baseUrl.
        var provider = await _db.FiscalProviderSettings
            .AsNoTracking()
            .Where(x => x.TenantId == doc.TenantId && x.BranchId == doc.BranchId && x.DeletedAt == null && x.Status == "active")
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct);

        if (provider is not null)
        {
            var type = (provider.ProviderType ?? "").Trim().ToLowerInvariant();
            if (type is "focus" or "focusnfe")
            {
                if (string.IsNullOrWhiteSpace(provider.ApiKey))
                    return new FiscalPreflightError("PROVIDER_APIKEY_MISSING", "fiscal_provider_settings.api_key", "Token da Focus NFe não configurado.", "Configure o token (apiKey) do provider Focus NFe.", FiscalPreflightCategory.Provider);
                if (string.IsNullOrWhiteSpace(provider.BaseUrl))
                    return new FiscalPreflightError("PROVIDER_BASEURL_MISSING", "fiscal_provider_settings.base_url", "BaseUrl do provider Focus NFe não configurada.", "Configure a BaseUrl (homologação/produção) do provider Focus NFe.", FiscalPreflightCategory.Provider);
            }
        }

        if (string.IsNullOrWhiteSpace(settings.Crt))
            return new FiscalPreflightError("EMIT_CRT_MISSING", "fiscal_company_settings.crt", "CRT do emitente não informada.", "Preencha o CRT (regime tributário) do emitente.", FiscalPreflightCategory.Emitente);

        // CSC obrigatório para NFC-e (modelo 65)
        if (string.Equals(doc.Model, "65", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(settings.CscToken) || string.IsNullOrWhiteSpace(settings.CscId))
            {
                return new FiscalPreflightError(
                    "EMIT_CSC_MISSING",
                    "fiscal_company_settings.csc",
                    "CSC não configurado para NFC-e.",
                    "Configure o CSC (token e id) no emitente.",
                    FiscalPreflightCategory.Emitente);
            }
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

    private static BranchAddress? TryParseAddress(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try
        {
            return JsonSerializer.Deserialize<BranchAddress>(raw, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch
        {
            return null;
        }
    }

    private sealed class BranchAddress
    {
        public string? Logradouro { get; set; }
        public string? Numero { get; set; }
        public string? Bairro { get; set; }
        public string? Cep { get; set; }
    }
}
