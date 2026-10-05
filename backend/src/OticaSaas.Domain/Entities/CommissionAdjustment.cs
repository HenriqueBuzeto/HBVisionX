using System;

namespace OticaSaas.Domain.Entities;

public class CommissionAdjustment : AuditableEntity
{
    public Guid CommissionEntryId { get; set; }
    public Guid BranchId { get; set; }
    
    public string AdjustmentType { get; set; } = string.Empty;
    public decimal Amount { get; set; } // Positive value representing the reduction/reversal amount
    public string? Reason { get; set; }
    
    public Guid? SourceReturnId { get; set; } // If generated from a return
    public string IdempotencyKey { get; set; } = string.Empty; 
    
    public CommissionEntry? CommissionEntry { get; set; }
}
