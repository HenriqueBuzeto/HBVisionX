using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CommunicationDeadLetter
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    
    public Guid CommunicationMessageId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Recipient { get; set; } = string.Empty;

    [Required]
    public string PayloadJson { get; set; } = "{}";

    public string? FailureReason { get; set; }
    
    [MaxLength(50)]
    public string? ProviderName { get; set; }

    public int RetryCount { get; set; }
    public string? LastError { get; set; }

    public DateTimeOffset MovedAt { get; set; }
    
    public DateTimeOffset? ReprocessedAt { get; set; }
    public Guid? RepprocessedBy { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "open"; // open, reprocessed, ignored

    public string? IgnoreReason { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public CommunicationMessage? CommunicationMessage { get; set; }
}
