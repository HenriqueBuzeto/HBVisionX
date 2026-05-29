namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedAgreementDto
{
    public Guid AgreementId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public bool Active { get; init; }
}
