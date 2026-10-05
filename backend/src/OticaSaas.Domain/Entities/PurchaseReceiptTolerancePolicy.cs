using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseReceiptTolerancePolicy : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? ProductId { get; set; }

    public string ToleranceType { get; set; } = "PERCENTAGE"; // PERCENTAGE, ABSOLUTE_QUANTITY
    public decimal ToleranceValue { get; set; }
    public bool IsActive { get; set; } = true;
}
