namespace OticaSaas.Api.Contracts.Stock;

public sealed class StockMovementDto
{
    public Guid Id { get; set; }

    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }

    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }

    public decimal QuantityDelta { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }

    public string MovementType { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Origin { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public Guid? UserId { get; set; }
    public string? UserName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string Status { get; set; } = "active";
}
