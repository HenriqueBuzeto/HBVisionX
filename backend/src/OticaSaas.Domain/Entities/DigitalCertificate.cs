namespace OticaSaas.Domain.Entities;

public sealed class DigitalCertificate : AuditableEntity
{
    public Guid BranchId { get; set; }

    public string Type { get; set; } = "A1";
    public string FileStorageKey { get; set; } = string.Empty;
    public string? PasswordEncrypted { get; set; }
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    public string? Thumbprint { get; set; }
    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
}
