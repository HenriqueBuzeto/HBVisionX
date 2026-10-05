using System;

namespace OticaSaas.Domain.Entities;

public class ProductModel : AuditableEntity
{
    public Guid BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string NormalizedCode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;

    public ProductBrand? Brand { get; set; }
}
