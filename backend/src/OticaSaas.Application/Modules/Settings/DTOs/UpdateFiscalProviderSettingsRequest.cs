namespace OticaSaas.Application.Modules.Settings.DTOs;

public record UpdateFiscalProviderSettingsRequest
{
    public string ProviderType { get; init; } = string.Empty;
    public string? ApiKey { get; init; }
    public string? BaseUrl { get; init; }
    public string Environment { get; init; } = "homologation";
}
