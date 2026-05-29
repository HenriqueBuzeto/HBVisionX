namespace OticaSaas.Api.Contracts.Customers.Agreements.Links;

public sealed class CustomerAgreementLinkDto
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }
    public Guid AgreementId { get; init; }

    public string AgreementName { get; init; } = string.Empty;
    public string? AgreementCode { get; init; }

    public string? CardNumber { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool IsPrimary { get; init; }
    public bool Active { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
