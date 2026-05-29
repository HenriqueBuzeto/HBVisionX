namespace OticaSaas.Api.Contracts.Customers.Blocks;

public sealed class CustomerBlockListResponse
{
    public List<CustomerBlockDto> Items { get; init; } = [];
}
