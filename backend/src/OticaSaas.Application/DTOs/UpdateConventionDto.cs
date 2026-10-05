namespace OticaSaas.Application.DTOs;

public record UpdateConventionDto
{
    public required string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Description { get; init; }
    public decimal? DefaultDiscountPercentage { get; init; }
    public bool IsActive { get; init; } = true;
}
