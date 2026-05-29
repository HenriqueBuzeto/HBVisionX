namespace OticaSaas.Api.Contracts.Stock;

public sealed class CreateStockAdjustmentRequest
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public decimal QuantityDelta { get; set; }
    public string? Reason { get; set; }
    public string? Observation { get; set; }
}
