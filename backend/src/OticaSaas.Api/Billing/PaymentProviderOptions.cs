namespace OticaSaas.Api.Billing;

public enum PaymentProviderType
{
    Fake = 0,
    Asaas = 1
}

public sealed class PaymentProviderOptions
{
    public const string SectionName = "Billing";

    public PaymentProviderType ProviderType { get; set; } = PaymentProviderType.Fake;

    public AsaasOptions Asaas { get; set; } = new();
}

public sealed class AsaasOptions
{
    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }

    public string? WebhookAuthToken { get; set; }
}
