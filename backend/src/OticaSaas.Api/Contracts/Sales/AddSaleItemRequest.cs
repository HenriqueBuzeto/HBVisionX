namespace OticaSaas.Api.Contracts.Sales;

public sealed class AddSaleItemRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Description { get; set; }

    // Campos de desconto aplicado do commercial-context
    public decimal DiscountValue { get; set; }
    public decimal DiscountPercentage { get; set; }
    public string? DiscountSource { get; set; }
    public Guid? DiscountRuleId { get; set; }
    public Guid? DiscountApprovedByUserId { get; set; }
}
