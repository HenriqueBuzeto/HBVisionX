using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantSubscription
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid SubscriptionPlanId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "active"; // active, past_due, blocked, suspended, canceled

    public DateTimeOffset PeriodStart { get; set; }
    public DateTimeOffset PeriodEnd { get; set; }
    public DateTimeOffset? LastBilledAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public SubscriptionPlan? SubscriptionPlan { get; set; }
}
