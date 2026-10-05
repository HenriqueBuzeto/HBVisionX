using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class SecurityAuditEvent
{
    [Key]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventName { get; set; } = string.Empty; // brute_force_attempt, account_locked, session_anomaly, token_reuse

    [Required]
    [MaxLength(45)]
    public string IpAddress { get; set; } = string.Empty;

    [Required]
    public string UserAgent { get; set; } = string.Empty;

    public string? Details { get; set; }

    [Required]
    [MaxLength(20)]
    public string Severity { get; set; } = "info"; // info, warning, critical

    public Guid? CorrelationId { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
