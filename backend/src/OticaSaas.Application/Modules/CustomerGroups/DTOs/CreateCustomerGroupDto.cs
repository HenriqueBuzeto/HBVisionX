namespace OticaSaas.Application.Modules.CustomerGroups.DTOs;

public record CreateCustomerGroupDto
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public decimal? DefaultDiscountPercentage { get; init; }
    public bool IsActive { get; init; } = true;
}
