namespace OticaSaas.Application.Modules.Customers.DTOs;

public record CreateCustomerDto
{
    public required string Name { get; init; }
    public string? Cpf { get; init; }
    public string? Rg { get; init; }
    public DateOnly? BirthDate { get; init; }
    public string? Gender { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Whatsapp { get; init; }
    public string? Address { get; init; }
    public string[]? Tags { get; init; }
    public string? Notes { get; init; }
    public Guid? OriginBranchId { get; init; }
    public Guid? InsuranceId { get; init; }
    public string? CustomerType { get; init; }
}
