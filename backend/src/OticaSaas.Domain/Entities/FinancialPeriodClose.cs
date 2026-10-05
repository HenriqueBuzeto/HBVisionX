using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public sealed class FinancialPeriodClose
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }

    public FinancialPeriodStatus Status { get; set; } = FinancialPeriodStatus.OPEN;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    
    public DateTimeOffset? ClosingStartedAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }
    [MaxLength(100)]
    public string? ClosedByUserId { get; set; }

    public DateTimeOffset? ReopenedAt { get; set; }
    [MaxLength(100)]
    public string? ReopenedByUserId { get; set; }
    public string? ReopenReason { get; set; }

    public int RevisionNumber { get; set; } = 1;

    // Navigation
    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }

    public ICollection<FinancialPeriodValidationItem> ValidationItems { get; set; } = new List<FinancialPeriodValidationItem>();
    public ICollection<FinancialPeriodSnapshot> Snapshots { get; set; } = new List<FinancialPeriodSnapshot>();
    public ICollection<FinancialPeriodLog> Logs { get; set; } = new List<FinancialPeriodLog>();
}

public sealed class FinancialPeriodValidationItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PeriodCloseId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ValidationCode { get; set; } = string.Empty; // CASH_SESSION_OPEN, FISCAL_PENDING, CRITICAL_DIVERGENCE, UNASSIGNED_MOVEMENT, BALANCE_MISMATCH, DRE_FAILED, REPORT_FAILED, OVERDUE_RECEIVABLE, OVERDUE_PAYABLE

    public FinancialValidationCategory Category { get; set; } // BLOCKING, WARNING
    public FinancialValidationState State { get; set; } // PENDING, PASSED, ACKNOWLEDGED_WARNING, FAILED

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public int PendingCount { get; set; }
    public decimal PendingAmount { get; set; }

    public string? Justification { get; set; }
    [MaxLength(100)]
    public string? JustifiedByUserId { get; set; }
    public DateTimeOffset? JustifiedAt { get; set; }

    [ForeignKey(nameof(PeriodCloseId))]
    public FinancialPeriodClose? PeriodClose { get; set; }
}

public sealed class FinancialPeriodSnapshot
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PeriodCloseId { get; set; }
    public int SnapshotVersion { get; set; } = 1;

    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset SourceCutoffAt { get; set; } = DateTimeOffset.UtcNow;

    public decimal GrossRevenue { get; set; }
    public decimal NetRevenue { get; set; }
    public decimal HistoricalCpvCost { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal Ebitda { get; set; }
    public decimal NetProfit { get; set; }
    public decimal FinalBankBalance { get; set; }
    public decimal TotalOverdueReceivables { get; set; }
    public decimal TotalOverduePayables { get; set; }
    public decimal TotalUnreconciledAmount { get; set; }

    [Required]
    public string ReportsArchiveJson { get; set; } = "{}"; // JSON containing ExportIds & FileHashes for the 7 official reports

    [Required]
    [MaxLength(100)]
    public string DataHash { get; set; } = string.Empty; // SHA-256 hash of entire snapshot dataset

    [ForeignKey(nameof(PeriodCloseId))]
    public FinancialPeriodClose? PeriodClose { get; set; }
}

public sealed class FinancialPeriodLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PeriodCloseId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty; // PRE_CHECK, ACKNOWLEDGE_WARNING, START_CLOSING, CLOSED, REOPEN_REQUESTED, REOPENED, MUTATION_BLOCKED

    [Required]
    [MaxLength(100)]
    public string PerformedByUserId { get; set; } = string.Empty;

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public FinancialPeriodStatus PreviousStatus { get; set; }
    public FinancialPeriodStatus NewStatus { get; set; }

    public string? DetailsJson { get; set; }

    [ForeignKey(nameof(PeriodCloseId))]
    public FinancialPeriodClose? PeriodClose { get; set; }
}
