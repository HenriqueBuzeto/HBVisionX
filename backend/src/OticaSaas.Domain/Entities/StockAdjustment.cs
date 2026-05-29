namespace OticaSaas.Domain.Entities;

public sealed class StockAdjustment : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }

    public decimal QuantityDelta { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string Observation { get; set; } = string.Empty;

    public string Status { get; set; } = "pending";

    public DateTimeOffset? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }

    public DateTimeOffset? RejectedAt { get; set; }
    public Guid? RejectedBy { get; set; }
    public string? RejectionReason { get; set; }

    public decimal? QuantityBefore { get; set; }
    public decimal? QuantityAfter { get; set; }
}
