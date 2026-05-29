namespace OticaSaas.Domain.Entities;

public sealed class FiscalDocumentItem : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid FiscalDocumentId { get; set; }
    public Guid ProductId { get; set; }

    public string Description { get; set; } = string.Empty;
    public string? Ncm { get; set; }
    public string? Cest { get; set; }
    public string? Cfop { get; set; }

    public string Unit { get; set; } = "UN";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal Discount { get; set; }

    public FiscalDocument? FiscalDocument { get; set; }
    public Product? Product { get; set; }
}
