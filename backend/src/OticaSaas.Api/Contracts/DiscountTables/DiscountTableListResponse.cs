namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableListResponse
{
    public List<DiscountTableDto> Items { get; init; } = [];
}
