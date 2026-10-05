namespace OticaSaas.Application.Modules.Stock.DTOs;

public record StockBalanceDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid BranchId { get; init; }
    public Guid ProductId { get; init; }
    public string? BranchName { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string? Sku { get; init; }
    public decimal PhysicalQty { get; init; }
    public decimal ReservedQty { get; init; }
    public decimal InTransferQty { get; init; }
    public decimal InConditionalQty { get; init; }
    public decimal BlockedQty { get; init; }
    public decimal ConsignedQty { get; init; }
    public decimal AvailableQty { get; init; }
    public string Status { get; init; } = "active";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
