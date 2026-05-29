namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class UpsertDiscountTableRuleRequest
{
    public Guid? ProductCategoryId { get; init; }
    public Guid? ProductBrandId { get; init; }
    public Guid? ProductId { get; init; }

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }

    public bool RequiresApproval { get; init; }

    public DateOnly? ValidFrom { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool Active { get; init; } = true;
}
