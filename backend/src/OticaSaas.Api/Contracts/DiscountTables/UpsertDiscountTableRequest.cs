namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class UpsertDiscountTableRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    public string Scope { get; init; } = "commercial";

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }

    public DateOnly? ValidFrom { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool IsCumulative { get; init; }
    public bool RequiresApproval { get; init; }

    public bool Active { get; init; } = true;
}
