using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public sealed class FinancialApprovalPolicy : ITenantScopedEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public ApprovalOperationType OperationType { get; set; }

    [MaxLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    public decimal MinAmount { get; set; } = 0m;
    public decimal MaxAmount { get; set; } = decimal.MaxValue;

    [Required]
    [MaxLength(100)]
    public string RequiredPermissionCode { get; set; } = string.Empty; // e.g. "financial.approval.manager", "financial.approval.cfo"

    public int RequiredApprovalsCount { get; set; } = 1;

    public int SlaMinutes { get; set; } = 1440; // Default 24h

    public bool IsActive { get; set; } = true;
    public int PriorityOrder { get; set; } = 1; // Deterministic evaluation order (higher priority first)

    public bool AllowSelfApproval { get; set; } = false; // Maker-checker enforcement

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }
}

public sealed class FinancialApprovalRequest : ITenantScopedEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public Guid PolicyId { get; set; }

    public ApprovalOperationType OperationType { get; set; }

    [Required]
    [MaxLength(100)]
    public string SourceEntityType { get; set; } = string.Empty; // Sale, FinancialReceivable, FinancialPeriodClose, etc.

    [Required]
    [MaxLength(100)]
    public string SourceEntityId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SourceNumber { get; set; } // VEN-2026-0012, REC-001, etc.

    public decimal RequestedAmount { get; set; }

    [Required]
    [MaxLength(100)]
    public string RequestedByUserId { get; set; } = string.Empty;

    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public string Reason { get; set; } = string.Empty;

    [Required]
    public string PayloadSnapshotJson { get; set; } = "{}"; // Frozen snapshot of target state before approval

    public FinancialApprovalRequestStatus Status { get; set; } = FinancialApprovalRequestStatus.PENDING;

    public DateTimeOffset ExpiresAt { get; set; }

    public int Version { get; set; } = 1;

    public DateTimeOffset? ExecutedAt { get; set; }
    public string? ExecutionErrorMessage { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Branch? Branch { get; set; }

    [ForeignKey(nameof(PolicyId))]
    public FinancialApprovalPolicy? Policy { get; set; }

    public ICollection<FinancialApprovalStep> Steps { get; set; } = new List<FinancialApprovalStep>();
    public ICollection<FinancialApprovalAuditLog> AuditLogs { get; set; } = new List<FinancialApprovalAuditLog>();
}

public sealed class FinancialApprovalStep
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RequestId { get; set; }

    public int StepOrder { get; set; } = 1;

    [Required]
    [MaxLength(100)]
    public string RequiredPermissionCode { get; set; } = string.Empty;

    public ApprovalStepStatus Status { get; set; } = ApprovalStepStatus.PENDING;

    [MaxLength(100)]
    public string? DecidedByUserId { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public string? DecisionComment { get; set; }

    [ForeignKey(nameof(RequestId))]
    public FinancialApprovalRequest? Request { get; set; }
}

public sealed class FinancialApprovalAuditLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RequestId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty; // REQUESTED, STEP_APPROVED, STEP_REJECTED, EXECUTED, FAILED, CANCELLED, EXPIRED

    public int StepOrder { get; set; }

    [Required]
    [MaxLength(100)]
    public string PerformedByUserId { get; set; } = string.Empty;

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    [MaxLength(100)]
    public string? IpAddress { get; set; }

    [MaxLength(100)]
    public string? PolicyVersionApplied { get; set; }

    public string? Comment { get; set; }
    public string? DetailsJson { get; set; }

    [ForeignKey(nameof(RequestId))]
    public FinancialApprovalRequest? Request { get; set; }
}
