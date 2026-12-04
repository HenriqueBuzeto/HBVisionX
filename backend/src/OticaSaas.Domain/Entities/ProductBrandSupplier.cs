using System;

namespace OticaSaas.Domain.Entities;

public sealed class ProductBrandSupplier : AuditableEntity
{
    public Guid BrandId { get; set; }
    public Guid SupplierId { get; set; }

    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }

    public ProductBrand? Brand { get; set; }
    public Supplier? Supplier { get; set; }
}
