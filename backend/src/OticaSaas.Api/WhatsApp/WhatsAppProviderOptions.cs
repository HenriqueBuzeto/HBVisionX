namespace OticaSaas.Api.WhatsApp;

public sealed class WhatsAppProviderOptions
{
    public const string SectionName = "WhatsApp";

    public string DefaultProvider { get; set; } = "meta";

    public MetaOptions Meta { get; set; } = new();
    public ZApiOptions ZApi { get; set; } = new();
    public EvolutionOptions Evolution { get; set; } = new();
}

public sealed class MetaOptions
{
    public string AccessToken { get; set; } = string.Empty;
    public string PhoneNumberId { get; set; } = string.Empty;
}

public sealed class ZApiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string InstanceId { get; set; } = string.Empty;
}

public sealed class EvolutionOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string InstanceUrl { get; set; } = string.Empty;
}
