namespace OticaSaas.Api.Fiscal;

public enum FiscalProviderType
{
    Fake = 0,
    FocusNFe = 1,
    Mock = 2
}

public enum FiscalEnvironment
{
    Homologation = 0,
    Production = 1
}

public sealed class FiscalProviderOptions
{
    public const string SectionName = "Fiscal";

    public FiscalProviderType ProviderType { get; set; } = FiscalProviderType.Fake;
    public FiscalEnvironment Environment { get; set; } = FiscalEnvironment.Homologation;

    public FocusNFeOptions FocusNFe { get; set; } = new();
}

public sealed class FocusNFeOptions
{
    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }
}
