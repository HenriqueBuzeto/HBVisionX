namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedGroupsResponse
{
    public List<DiscountTableLinkedCustomerGroupDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
