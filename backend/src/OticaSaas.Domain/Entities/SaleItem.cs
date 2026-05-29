namespace OticaSaas.Domain.Entities;

public class SaleItem : AuditableEntity
{
    public Guid SaleId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? ProductId { get; set; }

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
}
