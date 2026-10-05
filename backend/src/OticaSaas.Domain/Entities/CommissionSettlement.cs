using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class CommissionSettlement : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid SellerId { get; set; }
    
    public string CompetencyPeriod { get; set; } = string.Empty;
    
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = Constants.CommissionConstants.EntryStatus.Pending; // Reuse statuses or specific ones
    
    public DateTimeOffset? PaidAt { get; set; }
    public string? PaymentReference { get; set; }
    
    public long Version { get; set; } = 1;
    
    public Branch? Branch { get; set; }
    public User? Seller { get; set; }
}
