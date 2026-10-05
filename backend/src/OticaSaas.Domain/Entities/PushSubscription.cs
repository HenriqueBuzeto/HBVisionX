using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class PushSubscription
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerPortalAccountId { get; set; }

    [Required]
    public string Endpoint { get; set; } = string.Empty;

    [Required]
    public string P256dh { get; set; } = string.Empty;

    [Required]
    public string Auth { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset? LastUsedAt { get; set; }
    
    [Required]
    public string UserAgent { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string DeviceType { get; set; } = "unknown"; // mobile, desktop, tablet, unknown

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public CustomerPortalAccount? CustomerPortalAccount { get; set; }
}
