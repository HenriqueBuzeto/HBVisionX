using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class WebhookSubscription
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    [Required]
    public string TargetUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Secret { get; set; } = string.Empty;

    [Required]
    public string SubscribedEvents { get; set; } = string.Empty; // e.g. "sale.created,workorder.ready"

    public bool IsActive { get; set; } = true;

    // Retry & health fields
    public int MaxRetryAttempts { get; set; } = 5;
    public DateTimeOffset? LastDeliveryAt { get; set; }
    public int FailureCount { get; set; } = 0;

    // Navigation
    public Tenant? Tenant { get; set; }
}
