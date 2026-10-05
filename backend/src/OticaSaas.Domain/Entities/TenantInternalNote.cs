using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantInternalNote : BaseEntity
{
    public Guid TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "General"; // Financial, Operational, Support, etc.

    [Required]
    public string Note { get; set; } = string.Empty;

    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsPinned { get; set; }
}
