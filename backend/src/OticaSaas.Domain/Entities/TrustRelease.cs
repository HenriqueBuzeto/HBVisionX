using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TrustRelease : AuditableEntity
{
    [Required]
    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset EndDate { get; set; }

    public Guid RequestedByUserId { get; set; }
    public Guid ApprovedByUserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string PreviousBillingStatus { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string PreviousAccessStatus { get; set; } = string.Empty;

    public int MaximumDaysAllowed { get; set; }
    public bool IsExpiredAutomatically { get; set; }
    public string? ExpirationReason { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "active"; // active, expired, revoked

    public string? Observations { get; set; }
    
    // Navigation
    public Tenant? Tenant { get; set; }
    
    // Nullable BranchId for multi-filial preparedness
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
}
