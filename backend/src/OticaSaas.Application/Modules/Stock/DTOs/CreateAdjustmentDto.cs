namespace OticaSaas.Application.Modules.Stock.DTOs;

public record CreateAdjustmentDto
{
    public required Guid BranchId { get; init; }
    public required Guid ProductId { get; init; }
    public required decimal NewQuantity { get; init; }
    public required string Reason { get; init; }
    public string? Notes { get; init; }
}
