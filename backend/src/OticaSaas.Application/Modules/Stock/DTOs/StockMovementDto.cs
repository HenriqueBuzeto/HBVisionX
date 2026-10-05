namespace OticaSaas.Application.Modules.Stock.DTOs;

public record StockMovementDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid BranchId { get; init; }
    public Guid ProductId { get; init; }
    public string? BranchName { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string? Sku { get; init; }
    public decimal QuantityDelta { get; init; }
    public decimal QuantityBefore { get; init; }
    public decimal QuantityAfter { get; init; }
    public string MovementType { get; init; } = string.Empty;
    public string? ReferenceType { get; init; }
    public Guid? ReferenceId { get; init; }
    public string? Reason { get; init; }
    public string? Notes { get; init; }
    public Guid? UserId { get; init; }
    public string Status { get; init; } = "posted";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
