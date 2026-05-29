namespace OticaSaas.Api.Contracts.Customers.Agreements;

public sealed class CustomerAgreementListResponse
{
    public List<CustomerAgreementDto> Items { get; init; } = [];
}
