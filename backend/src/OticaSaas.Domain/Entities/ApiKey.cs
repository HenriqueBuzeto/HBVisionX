using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class ApiKey
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string KeyHash { get; set; } = string.Empty;

    [Required]
    public string Scopes { get; set; } = string.Empty; // e.g. "read:sales,write:sales"

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }

    // Audit fields
    public DateTimeOffset? LastUsedAt { get; set; }
    
    [MaxLength(45)]
    public string? LastUsedIp { get; set; }
    
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? CreatedByUserId { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
