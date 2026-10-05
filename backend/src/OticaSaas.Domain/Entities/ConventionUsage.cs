using System;

namespace OticaSaas.Domain.Entities;

public class ConventionUsage : AuditableEntity
{
    public Guid ConventionId { get; set; }
    public Guid ConventionRuleId { get; set; }
    public Guid ConventionMemberId { get; set; }
    
    public Guid BranchId { get; set; }
    
    public Guid SaleId { get; set; }
    
    public decimal DiscountApplied { get; set; }
    public decimal EligibleAmount { get; set; }
    
    // Snapshots of the rule at the time of usage (never recalculate historical)
    public decimal SnapshotRulePercentage { get; set; }
    public decimal SnapshotRuleFixedAmount { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
    
    public Convention? Convention { get; set; }
    public ConventionMember? Member { get; set; }
    public Sale? Sale { get; set; }
}
