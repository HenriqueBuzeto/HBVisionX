namespace OticaSaas.Api.Contracts.Customers.Groups;

public sealed class CustomerGroupMemberDto
{
    public Guid CustomerId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Cpf { get; init; }
    public string? Phone { get; init; }

    public bool Active { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
