using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CommunicationOutboxEvent
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    public string PayloadJson { get; set; } = "{}";

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "pending"; // pending, processed, failed

    public int Attempts { get; set; } = 0;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? LastError { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
