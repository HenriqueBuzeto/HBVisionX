using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class InstalledMarketplaceApp
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid MarketplaceAppId { get; set; }

    public DateTimeOffset InstalledAt { get; set; }
    public Guid InstalledBy { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "installed"; // installed, suspended, uninstalled

    public string? ScopesGranted { get; set; } // comma separated

    // Navigation
    public Tenant? Tenant { get; set; }
    public MarketplaceApp? MarketplaceApp { get; set; }
}
