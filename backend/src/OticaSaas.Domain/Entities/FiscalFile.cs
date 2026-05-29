namespace OticaSaas.Domain.Entities;

public sealed class FiscalFile : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid FiscalDocumentId { get; set; }

    public string FileType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string? ContentBase64 { get; set; }
    public string? HashSha256 { get; set; }
    public long? SizeBytes { get; set; }

    public FiscalDocument? FiscalDocument { get; set; }
}
