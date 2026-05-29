namespace OticaSaas.Api.Contracts.Customers.Groups;

public sealed class CustomerGroupListResponse
{
    public List<CustomerGroupDto> Items { get; init; } = [];
}
