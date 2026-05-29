namespace OticaSaas.Api.Contracts.Customers.Groups;

public sealed class CustomerGroupMembersResponse
{
    public List<CustomerGroupMemberDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
