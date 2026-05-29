namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedCustomerDto
{
    public Guid CustomerId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Cpf { get; init; }
    public string? Phone { get; init; }
    public Guid? OriginBranchId { get; init; }
    public string? OriginBranchName { get; init; }
    public bool Active { get; init; }
}
