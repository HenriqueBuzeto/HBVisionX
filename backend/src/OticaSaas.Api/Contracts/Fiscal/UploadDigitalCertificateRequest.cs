namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class UploadDigitalCertificateRequest
{
    public Guid BranchId { get; set; }

    public string Type { get; set; } = "A1";
    public string FileStorageKey { get; set; } = string.Empty;
    public string? PasswordEncrypted { get; set; }
    public string? Thumbprint { get; set; }
    public string Status { get; set; } = "active";

    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
}
