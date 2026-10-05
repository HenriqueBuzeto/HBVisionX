namespace OticaSaas.Application.Modules.Origins.DTOs;

public record UpdateOriginDto
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; }
}
