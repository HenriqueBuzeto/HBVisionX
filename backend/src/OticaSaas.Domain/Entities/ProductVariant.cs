using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public sealed class ProductVariant : AuditableEntity
{
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Ean { get; set; }
    public string? Color { get; set; }
    public string? Size { get; set; }
    public string? Attributes { get; set; }
    public bool IsActive { get; set; } = true;

    public Product? Product { get; set; }
    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
}
