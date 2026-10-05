namespace OticaSaas.Application.Modules.Sales.DTOs;

public record SaleItemDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid SaleId { get; init; }
    public Guid BranchId { get; init; }
    public Guid? ProductId { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal { get; init; }
    public string? DiscountSource { get; init; }
    public Guid? DiscountRuleId { get; init; }
    public decimal DiscountPercentage { get; init; }
    public decimal DiscountValue { get; init; }
    public Guid? DiscountApprovedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }

    // Navigation properties
    public string? ProductName { get; init; }
    public string? ProductSku { get; init; }
}
