namespace OticaSaas.Api.WhatsApp;

public sealed class WhatsAppProviderResolver
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _providerTypes;

    public WhatsAppProviderResolver(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _providerTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            { "meta", typeof(MetaProvider) },
            { "zapi", typeof(ZApiProvider) },
            { "evolution", typeof(EvolutionProvider) }
        };
    }

    public IWhatsAppProvider GetProvider(string providerName)
    {
        if (!_providerTypes.TryGetValue(providerName, out var providerType))
        {
            throw new ArgumentException($"Unknown WhatsApp provider: {providerName}", nameof(providerName));
        }

        return (IWhatsAppProvider)_serviceProvider.GetRequiredService(providerType);
    }

    public IEnumerable<string> GetAvailableProviders()
    {
        return _providerTypes.Keys;
    }
}
