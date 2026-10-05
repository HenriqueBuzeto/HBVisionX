using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class ReportExportAudit
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ReportType { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Format { get; set; } = string.Empty; // xlsx, csv, pdf

    [Required]
    [MaxLength(150)]
    public string RequestedBy { get; set; } = string.Empty;

    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public string FiltersJson { get; set; } = "{}";

    public int RowCount { get; set; }

    [Required]
    [MaxLength(100)]
    public string ExportId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FileHash { get; set; } = string.Empty;

    // Navigation
    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }
}
