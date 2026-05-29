namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalProviderSettingsDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string? BaseUrl { get; set; }
    public string? ApiKeyMasked { get; set; }
    public string Status { get; set; } = string.Empty;
}
