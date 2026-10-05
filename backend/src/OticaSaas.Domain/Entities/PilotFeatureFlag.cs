using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class PilotFeatureFlag
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FeatureKey { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public Guid? EnabledForTenant { get; set; }
    public Guid? EnabledForBranch { get; set; }

    public Guid? EnabledBy { get; set; }
    public DateTimeOffset EnabledAt { get; set; }

    public DateTimeOffset? ExpirationDate { get; set; }
    public string? Notes { get; set; }

    public double RolloutPercentage { get; set; } = 100.0;

    // Navigation
    public Tenant? Tenant { get; set; }
}
