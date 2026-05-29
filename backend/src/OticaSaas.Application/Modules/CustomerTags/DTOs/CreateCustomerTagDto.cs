namespace OticaSaas.Application.Modules.CustomerTags.DTOs;

public record CreateCustomerTagDto
{
    public required string Name { get; init; }
    public required string Color { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
    public int Order { get; init; } = 0;
}
