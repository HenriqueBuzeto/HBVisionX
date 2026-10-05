using System;

namespace OticaSaas.Domain.Entities;

public class SalesGoal : AuditableEntity
{
    public Guid? BranchId { get; set; }
    public Guid? SellerId { get; set; } // If both null, it's a Tenant Goal. If Seller null, it's a Branch Goal.
    
    public string CompetencyPeriod { get; set; } = string.Empty; // Format YYYY-MM
    public decimal TargetAmount { get; set; }
    public decimal RealizedAmount { get; set; }

    public ICollection<SalesGoalEventLog> EventLogs { get; set; } = [];

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTimeOffset PeriodStart { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTimeOffset PeriodEnd { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal AchievedAmount { get; set; }
    
    public string Status { get; set; } = "ACTIVE"; // ACTIVE, CLOSED, CANCELED
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    
    public long Version { get; set; } = 1;
    
    public decimal AchievedPercentage => TargetAmount > 0 ? (RealizedAmount / TargetAmount) * 100m : 0;
}
