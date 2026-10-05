using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.FinancialApproval.Dtos;

public sealed record ApprovalStepDto(
    Guid Id,
    int StepOrder,
    string RequiredPermissionCode,
    ApprovalStepStatus Status,
    string? DecidedByUserId,
    DateTimeOffset? DecidedAt,
    string? DecisionComment
);

public sealed record ApprovalAuditLogDto(
    Guid Id,
    string Action,
    int StepOrder,
    string PerformedByUserId,
    DateTimeOffset Timestamp,
    string? Comment,
    string? DetailsJson
);

public sealed record ApprovalRequestDto(
    Guid Id,
    Guid TenantId,
    Guid? BranchId,
    Guid PolicyId,
    ApprovalOperationType OperationType,
    string SourceEntityType,
    string SourceEntityId,
    string? SourceNumber,
    decimal RequestedAmount,
    string RequestedByUserId,
    DateTimeOffset RequestedAt,
    string Reason,
    string PayloadSnapshotJson,
    FinancialApprovalRequestStatus Status,
    DateTimeOffset ExpiresAt,
    int Version,
    DateTimeOffset? ExecutedAt,
    string? ExecutionErrorMessage,
    IReadOnlyList<ApprovalStepDto> Steps,
    IReadOnlyList<ApprovalAuditLogDto> AuditLogs
);

public sealed record CreateApprovalRequestInputDto(
    Guid TenantId,
    Guid? BranchId,
    ApprovalOperationType OperationType,
    string SourceEntityType,
    string SourceEntityId,
    string? SourceNumber,
    decimal RequestedAmount,
    string RequestedByUserId,
    string Reason,
    string PayloadSnapshotJson
);

public sealed record MakeDecisionInputDto(
    Guid RequestId,
    Guid StepId,
    string ApproverUserId,
    string UserPermissionCode,
    bool Approve, // true = APPROVE, false = REJECT
    string? Comment,
    string? IpAddress = null
);
