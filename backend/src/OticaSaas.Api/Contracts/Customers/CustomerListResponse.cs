namespace OticaSaas.Api.Contracts.Customers;

public sealed class CustomerListResponse
{
    public IReadOnlyList<CustomerDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
