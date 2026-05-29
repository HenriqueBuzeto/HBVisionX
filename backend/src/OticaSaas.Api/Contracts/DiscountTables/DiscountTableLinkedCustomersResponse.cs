namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedCustomersResponse
{
    public List<DiscountTableLinkedCustomerDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
