namespace OticaSaas.Domain.Entities;

public sealed class FiscalEvent : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid FiscalDocumentId { get; set; }

    public string EventType { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";

    public string? Protocol { get; set; }
    public string? SefazStatusCode { get; set; }
    public string? SefazMessage { get; set; }

    public string? XmlStorageKey { get; set; }

    public FiscalDocument? FiscalDocument { get; set; }
}
