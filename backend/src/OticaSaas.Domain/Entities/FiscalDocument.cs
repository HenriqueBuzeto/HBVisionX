namespace OticaSaas.Domain.Entities;

public sealed class FiscalDocument : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid? SaleId { get; set; }
    public Guid? PurchaseInvoiceId { get; set; }

    public string Model { get; set; } = "65";
    public string OperationType { get; set; } = "sale";
    public string Environment { get; set; } = "homologation";

    public string Status { get; set; } = "draft";

    public string? AccessKey { get; set; }
    public int? Number { get; set; }
    public int? Series { get; set; }

    public string? Protocol { get; set; }
    public string? ReceiptNumber { get; set; }

    public string? SefazStatusCode { get; set; }
    public string? SefazMessage { get; set; }

    public DateTimeOffset? IssuedAt { get; set; }
    public DateTimeOffset? AuthorizedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public Branch? Branch { get; set; }

    public ICollection<FiscalDocumentItem> Items { get; set; } = new List<FiscalDocumentItem>();
    public ICollection<FiscalEvent> Events { get; set; } = new List<FiscalEvent>();
    public ICollection<FiscalFile> Files { get; set; } = new List<FiscalFile>();
}
