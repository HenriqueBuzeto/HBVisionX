namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class UpsertFiscalProviderSettingsRequest
{
    public Guid BranchId { get; set; }
    public string ProviderType { get; set; } = "fake";
    public string Environment { get; set; } = "homologation";

    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }

    public string Status { get; set; } = "active";
}
