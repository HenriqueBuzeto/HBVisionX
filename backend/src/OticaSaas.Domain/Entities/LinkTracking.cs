using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class LinkTracking
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CommunicationMessageId { get; set; }

    [Required]
    public string OriginalUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string TrackingToken { get; set; } = string.Empty;

    public int ClickCount { get; set; } = 0;
    
    public DateTimeOffset? FirstClickedAt { get; set; }
    public DateTimeOffset? LastClickedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public CommunicationMessage? CommunicationMessage { get; set; }
}
