using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class DownloadAuditLog
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid? CustomerId { get; set; }

    [Required]
    [MaxLength(50)]
    public string DocumentType { get; set; } = string.Empty; // warranty, delivery_receipt, summary

    [Required]
    [MaxLength(45)]
    public string IpAddress { get; set; } = string.Empty;

    [Required]
    public string UserAgent { get; set; } = string.Empty;

    public DateTimeOffset DownloadedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
