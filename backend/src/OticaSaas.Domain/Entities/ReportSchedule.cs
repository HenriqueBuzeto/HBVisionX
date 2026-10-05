using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OticaSaas.Domain.Entities;

public sealed class ReportSchedule
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ReportType { get; set; } = string.Empty; // AGING_RECEIVABLES, DRE_REPORT, etc.

    [Required]
    [MaxLength(20)]
    public string Format { get; set; } = "pdf"; // xlsx, csv, pdf

    [Required]
    public string FiltersJson { get; set; } = "{}";

    [Required]
    [MaxLength(50)]
    public string Frequency { get; set; } = "DAILY"; // DAILY, WEEKLY, MONTHLY

    [Required]
    [MaxLength(100)]
    public string TimeZone { get; set; } = "America/Sao_Paulo";

    [Required]
    [MaxLength(500)]
    public string Recipients { get; set; } = string.Empty; // comma-separated emails

    [Required]
    [MaxLength(200)]
    public string EmailSubject { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset? NextRunAt { get; set; }
    public DateTimeOffset? LastRunAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }
}

public sealed class ReportScheduleExecution
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ScheduleId { get; set; }
    public Guid TenantId { get; set; }

    public DateTimeOffset ExecutedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "SUCCESS"; // SUCCESS, FAILED

    public int RowCount { get; set; }

    [MaxLength(100)]
    public string ExportId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FileHash { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }

    // Navigation
    [ForeignKey(nameof(ScheduleId))]
    public ReportSchedule? Schedule { get; set; }
}
