namespace OticaSaas.Api.Contracts.Customers.Agreements.Links;

public sealed class UpsertCustomerAgreementLinkRequest
{
    public Guid AgreementId { get; init; }

    public string? CardNumber { get; init; }
    public DateOnly? ValidUntil { get; init; }

    public bool IsPrimary { get; init; }
    public bool Active { get; init; } = true;
}
