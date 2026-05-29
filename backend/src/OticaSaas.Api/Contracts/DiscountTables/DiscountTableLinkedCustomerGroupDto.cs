namespace OticaSaas.Api.Contracts.DiscountTables;

public sealed class DiscountTableLinkedCustomerGroupDto
{
    public Guid GroupId { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool Active { get; init; }
}
