using System;

namespace OticaSaas.Domain.Entities;

public class Product : AuditableEntity
{
    public string? Sku { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? ModelId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? CollectionId { get; set; }
    public string Status { get; set; } = "active";
    public decimal? Price { get; set; }
    public decimal? Cost { get; set; }
    public bool StockControl { get; set; } = true;
    public string? TaxProfile { get; set; }
    public string? Attributes { get; set; }

    public string? OriginSystem { get; set; }
    
    public string ProductType { get; set; } = "frame";

    public int Version { get; set; } = 1;

    public ProductBrand? Brand { get; set; }
    public ProductModel? Model { get; set; }
    public ProductCategory? Category { get; set; }
    public ProductCollection? Collection { get; set; }

    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
}
