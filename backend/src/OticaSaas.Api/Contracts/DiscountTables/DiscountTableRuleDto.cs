namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableRuleDto
{
    public Guid Id { get; init; }
    public Guid DiscountTableId { get; init; }

    public Guid? ProductCategoryId { get; init; }
    public Guid? ProductBrandId { get; init; }
    public Guid? ProductId { get; init; }

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }

    public bool RequiresApproval { get; init; }

    public DateOnly? ValidFrom { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool Active { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
