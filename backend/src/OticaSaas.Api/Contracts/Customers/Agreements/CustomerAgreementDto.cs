namespace OticaSaas.Api.Contracts.Customers.Agreements;

public sealed class CustomerAgreementDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Description { get; init; }

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }

    public bool RequiresAuthorization { get; init; }
    public bool RequiresCardNumber { get; init; }

    public DateOnly? ValidityStart { get; init; }
    public DateOnly? ValidityEnd { get; init; }

    public decimal? MaxDiscountPercentage { get; init; }

    public bool Active { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
