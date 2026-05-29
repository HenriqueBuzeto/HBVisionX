namespace OticaSaas.Domain.Entities;

public class StockMovement : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }

    public decimal QuantityDelta { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }

    public string MovementType { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public Guid? UserId { get; set; }

    public string Status { get; set; } = "posted";

    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
}
