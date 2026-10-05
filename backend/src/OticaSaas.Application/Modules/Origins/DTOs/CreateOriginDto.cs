namespace OticaSaas.Application.Modules.Origins.DTOs;

public record CreateOriginDto
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
