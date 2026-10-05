namespace OticaSaas.Application.Modules.Professions.DTOs;

public record CreateProfessionDto
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
