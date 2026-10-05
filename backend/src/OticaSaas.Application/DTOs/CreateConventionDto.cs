namespace OticaSaas.Application.DTOs;

public record CreateConventionDto
{
    public required string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Description { get; init; }
    public decimal DefaultDiscountPercentage { get; init; } = 0;
    public bool IsActive { get; init; } = true;
}
