using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class MarketplaceApp
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Publisher { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Version { get; set; } = "1.0.0";

    public string? IconUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? SupportUrl { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "general";

    public bool IsVerified { get; set; } = false;
    public bool IsActive { get; set; } = true;

    // OAuth Partner Ready
    [Required]
    [MaxLength(100)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string ClientSecretHash { get; set; } = string.Empty;

    public string? RedirectUris { get; set; } // comma separated
    public string? GrantTypes { get; set; } // e.g. "authorization_code,client_credentials"
}
