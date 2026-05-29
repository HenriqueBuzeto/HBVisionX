using Microsoft.Extensions.Options;

namespace OticaSaas.Api.Billing;

public sealed class PaymentProviderResolver
{
    private readonly IOptions<PaymentProviderOptions> _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILoggerFactory _loggerFactory;

    public PaymentProviderResolver(
        IOptions<PaymentProviderOptions> options,
        IHttpClientFactory httpClientFactory,
        ILoggerFactory loggerFactory)
    {
        _options = options;
        _httpClientFactory = httpClientFactory;
        _loggerFactory = loggerFactory;
    }

    public (IPaymentProvider Provider, PaymentProviderType Type) Resolve()
    {
        var opts = _options.Value;

        if (opts.ProviderType == PaymentProviderType.Asaas)
        {
            var http = _httpClientFactory.CreateClient("payments.asaas");
            var logger = _loggerFactory.CreateLogger<AsaasPaymentProvider>();

            return (new AsaasPaymentProvider(http, _options, logger), PaymentProviderType.Asaas);
        }

        return (new FakePaymentProvider(), PaymentProviderType.Fake);
    }
}
