using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantSubscriptionAddOn
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantSubscriptionId { get; set; }
    public Guid SubscriptionAddOnId { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public DateTimeOffset ActivatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }

    // Navigation
    public TenantSubscription? TenantSubscription { get; set; }
    public SubscriptionAddOn? SubscriptionAddOn { get; set; }
}
