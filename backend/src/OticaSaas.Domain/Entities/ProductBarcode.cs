namespace OticaSaas.Domain.Entities;

public sealed class ProductBarcode : AuditableEntity
{
    public Guid ProductId { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? ProductVariantId { get; set; }
    
    public string Barcode { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public string Type { get; set; } = "ean";

    public Product? Product { get; set; }
}
