namespace OticaSaas.Application.Modules.Sales.DTOs;

public record AddSaleItemDto
{
    public required Guid ProductId { get; init; }
    public string? Description { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }
    public string? DiscountSource { get; init; }
    public Guid? DiscountRuleId { get; init; }
    public decimal DiscountPercentage { get; init; }
    public Guid? DiscountApprovedByUserId { get; init; }
}
