using System;

namespace OticaSaas.Domain.Entities;

public class PurchaseOrderSequence
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public int Year { get; set; }
    public int LastNumber { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
