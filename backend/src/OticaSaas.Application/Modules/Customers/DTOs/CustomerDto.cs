namespace OticaSaas.Application.Modules.Customers.DTOs;

public record CustomerDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid? OriginBranchId { get; init; }
    public string Name { get; init; } = string.Empty;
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
    public Guid? InsuranceId { get; init; }
    public string? CustomerType { get; init; }
    public string? Code { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
