namespace OticaSaas.Domain.Entities;

public class SaleItem : AuditableEntity
{
    public Guid SaleId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public string? DiscountSource { get; set; }
    public Guid? DiscountRuleId { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountValue { get; set; }
    public Guid? DiscountApprovedByUserId { get; set; }

    public Sale? Sale { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    // Historical Snapshots Tipados Imutáveis
    public decimal? UnitCostSnapshot { get; set; }
    public decimal? TotalCostSnapshot { get; set; }
    public string CostSource { get; set; } = "UNAVAILABLE"; // INVENTORY_WEIGHTED_AVERAGE, UNAVAILABLE
    public string CostStatus { get; set; } = "UNAVAILABLE"; // FINAL, UNAVAILABLE
    public DateTimeOffset? CostCapturedAt { get; set; }

    public Guid? BrandIdSnapshot { get; set; }
    public string? BrandNameSnapshot { get; set; }

    public Guid? ModelIdSnapshot { get; set; }
    public string? ModelCodeSnapshot { get; set; }

    public Guid? TaxonomyNodeIdSnapshot { get; set; }
    public string? TaxonomyPathSnapshot { get; set; }

    public Guid? ColorIdSnapshot { get; set; }
    public string? ColorNameSnapshot { get; set; }

    public Guid? ShapeIdSnapshot { get; set; }
    public string? ShapeNameSnapshot { get; set; }

    public Guid? GenderIdSnapshot { get; set; }
    public string? GenderNameSnapshot { get; set; }

    public Guid? CollectionIdSnapshot { get; set; }
    public string? CollectionNameSnapshot { get; set; }

    public ICollection<SaleItemAttributeSnapshot> AttributeSnapshots { get; set; } = new List<SaleItemAttributeSnapshot>();

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal DiscountAmount { get => DiscountValue; set => DiscountValue = value; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? ProductCategoryId { get => TaxonomyNodeIdSnapshot; set => TaxonomyNodeIdSnapshot = value; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? ProductBrandId { get => BrandIdSnapshot; set => BrandIdSnapshot = value; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal UnitPriceSnapshot { get => UnitPrice; set => UnitPrice = value; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? ProductNameSnapshot { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal TotalAmount { get => (Quantity * UnitPrice) - DiscountAmount; set { } }
}
