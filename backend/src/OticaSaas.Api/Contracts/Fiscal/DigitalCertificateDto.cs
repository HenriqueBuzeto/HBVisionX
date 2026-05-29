namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class DigitalCertificateDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;
    public string FileStorageKey { get; set; } = string.Empty;
    public string? Thumbprint { get; set; }
    public string Status { get; set; } = string.Empty;

    public string? ValidFrom { get; set; }
    public string? ValidUntil { get; set; }
}
