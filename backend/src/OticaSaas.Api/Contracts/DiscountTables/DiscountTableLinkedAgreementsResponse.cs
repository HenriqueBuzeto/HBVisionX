namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedAgreementsResponse
{
    public List<DiscountTableLinkedAgreementDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
