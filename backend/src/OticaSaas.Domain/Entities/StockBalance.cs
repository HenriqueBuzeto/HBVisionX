namespace OticaSaas.Domain.Entities;

public class StockBalance : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }

    public decimal PhysicalQty { get; set; }
    public decimal ReservedQty { get; set; }
    public decimal InTransferQty { get; set; }
    public decimal InConditionalQty { get; set; }
    public decimal BlockedQty { get; set; }
    public decimal ConsignedQty { get; set; }

    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
}
