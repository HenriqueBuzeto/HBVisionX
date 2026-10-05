using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Fiscal;

public sealed class FiscalProviderResolver
{
    private readonly AppDbContext _db;
    private readonly IOptions<FiscalProviderOptions> _fallbackOptions;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILoggerFactory _loggerFactory;

    public FiscalProviderResolver(
        AppDbContext db,
        IOptions<FiscalProviderOptions> fallbackOptions,
        IHttpClientFactory httpClientFactory,
        ILoggerFactory loggerFactory)
    {
        _db = db;
        _fallbackOptions = fallbackOptions;
        _httpClientFactory = httpClientFactory;
        _loggerFactory = loggerFactory;
    }

    public async Task<(IFiscalProvider Provider, FiscalProviderType Type, FiscalEnvironment Environment)> ResolveAsync(
        Guid tenantId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var row = await _db.FiscalProviderSettings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.BranchId == branchId && x.DeletedAt == null && x.Status == "active")
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return FromOptions(_fallbackOptions.Value);
        }

        var type = ParseProviderType(row.ProviderType) ?? _fallbackOptions.Value.ProviderType;
        var env = ParseEnvironment(row.Environment) ?? _fallbackOptions.Value.Environment;

        if (type == FiscalProviderType.FocusNFe)
        {
            var baseUrl = row.BaseUrl ?? _fallbackOptions.Value.FocusNFe.BaseUrl ?? "";
            var apiKey = row.ApiKey ?? _fallbackOptions.Value.FocusNFe.ApiKey ?? "";
            var http = _httpClientFactory.CreateClient("fiscal.focus");
            var logger = _loggerFactory.CreateLogger<FocusNFeProvider>();
            return (new FocusNFeProvider(http, logger, _db, baseUrl, apiKey, env.ToString().ToLowerInvariant()), type, env);
        }
        if (type == FiscalProviderType.Mock)
        {
            return (new MockFiscalProvider(), type, env);
        }

        return (new FakeFiscalProvider(), FiscalProviderType.Fake, env);
    }

    private (IFiscalProvider, FiscalProviderType, FiscalEnvironment) FromOptions(FiscalProviderOptions opts)
    {
        if (opts.ProviderType == FiscalProviderType.FocusNFe)
        {
            var http = _httpClientFactory.CreateClient("fiscal.focus");
            var logger = _loggerFactory.CreateLogger<FocusNFeProvider>();
            return (new FocusNFeProvider(http, logger, _db, opts.FocusNFe.BaseUrl ?? "", opts.FocusNFe.ApiKey ?? "", opts.Environment.ToString().ToLowerInvariant()), opts.ProviderType, opts.Environment);
        }
        if (opts.ProviderType == FiscalProviderType.Mock)
        {
            return (new MockFiscalProvider(), opts.ProviderType, opts.Environment);
        }

        return (new FakeFiscalProvider(), FiscalProviderType.Fake, opts.Environment);
    }

    private static FiscalProviderType? ParseProviderType(string? raw)
    {
        var v = (raw ?? "").Trim().ToLowerInvariant();
        return v switch
        {
            "focus" => FiscalProviderType.FocusNFe,
            "focusnfe" => FiscalProviderType.FocusNFe,
            "mock" => FiscalProviderType.Mock,
            "fake" => FiscalProviderType.Fake,
            _ => null
        };
    }

    private static FiscalEnvironment? ParseEnvironment(string? raw)
    {
        var v = (raw ?? "").Trim().ToLowerInvariant();
        return v switch
        {
            "homologation" => FiscalEnvironment.Homologation,
            "production" => FiscalEnvironment.Production,
            _ => null
        };
    }
}
