namespace OticaSaas.Application.Modules.CustomerTags.DTOs;

public record UpdateCustomerTagDto
{
    public required string Name { get; init; }
    public required string Color { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public int Order { get; init; }
}
