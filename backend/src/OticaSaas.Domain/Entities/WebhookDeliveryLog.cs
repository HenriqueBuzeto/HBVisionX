using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class WebhookDeliveryLog
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid WebhookSubscriptionId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventName { get; set; } = string.Empty;

    [Required]
    public string PayloadJson { get; set; } = string.Empty;

    public int? StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public int AttemptCount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Observability fields
    public Guid? CorrelationId { get; set; }
    public long DurationMs { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset? NextRetryAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public WebhookSubscription? WebhookSubscription { get; set; }
}
