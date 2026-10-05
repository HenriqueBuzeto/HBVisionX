namespace OticaSaas.Api.Contracts.Stock;

public sealed class StockAdjustmentDto
{
    public Guid Id { get; set; }

    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }

    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }

    public decimal PhysicalDelta { get; set; }
    public decimal? PhysicalBefore { get; set; }
    public decimal? PhysicalAfter { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string Observation { get; set; } = string.Empty;

    public string Status { get; set; } = "pending";

    public Guid? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Guid? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }

    public Guid? RejectedBy { get; set; }
    public string? RejectedByName { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }
}
