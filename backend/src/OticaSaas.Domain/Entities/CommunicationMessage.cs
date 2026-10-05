using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CommunicationMessage
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = string.Empty; // whatsapp, email, sms

    [Required]
    [MaxLength(150)]
    public string Recipient { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "pending"; // pending, scheduled, processing, sent, delivered, failed, cancelled

    public string? ProviderMessageId { get; set; }

    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int Retries { get; set; } = 0;

    public string PayloadJson { get; set; } = "{}";

    public DateTimeOffset CreatedAt { get; set; }

    // Refinements fields
    public Guid? CorrelationId { get; set; }
    public Guid? ParentMessageId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = "normal"; // low, normal, high, critical

    public DateTimeOffset? NextRetryAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public string? ProviderResponseJson { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
