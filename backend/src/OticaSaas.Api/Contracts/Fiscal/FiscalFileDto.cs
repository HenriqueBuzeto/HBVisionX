namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalFileDto
{
    public string Id { get; set; } = string.Empty;
    public string FiscalDocumentId { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}
