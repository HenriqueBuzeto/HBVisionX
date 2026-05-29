namespace OticaSaas.Domain.Entities;

public sealed class DiscountTableRule : AuditableEntity
{
    public Guid DiscountTableId { get; set; }

    public Guid? ProductCategoryId { get; set; }
    public Guid? ProductBrandId { get; set; }
    public Guid? ProductId { get; set; }

    public string DiscountType { get; set; } = "percentage";
    public decimal? DiscountValue { get; set; }

    public bool RequiresApproval { get; set; }

    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }

    public bool Active { get; set; } = true;

    public DiscountTable? DiscountTable { get; set; }
    public ProductCategory? ProductCategory { get; set; }
    public ProductBrand? ProductBrand { get; set; }
    public Product? Product { get; set; }
}
