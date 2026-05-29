namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    public string Scope { get; init; } = "commercial";

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }

    public DateOnly? ValidFrom { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool IsCumulative { get; init; }
    public bool RequiresApproval { get; init; }

    public bool Active { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
