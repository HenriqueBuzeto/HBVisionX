using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.FinancialPeriod.Dtos;

public sealed record PeriodStatusDto(
    Guid? PeriodCloseId,
    Guid TenantId,
    Guid BranchId,
    int Year,
    int Month,
    FinancialPeriodStatus Status,
    string StatusName,
    int RevisionNumber,
    DateTimeOffset? ClosedAt,
    string? ClosedByUserId,
    DateTimeOffset? ReopenedAt,
    string? ReopenedByUserId,
    string? ReopenReason
);

public sealed record PeriodValidationItemDto(
    Guid Id,
    string ValidationCode,
    FinancialValidationCategory Category,
    FinancialValidationState State,
    string Description,
    int PendingCount,
    decimal PendingAmount,
    string? Justification,
    string? JustifiedByUserId,
    DateTimeOffset? JustifiedAt
);

public sealed record PreCheckResultDto(
    Guid PeriodCloseId,
    FinancialPeriodStatus Status,
    bool CanProceedToClosing,
    int BlockingFailuresCount,
    int UnacknowledgedWarningsCount,
    IReadOnlyList<PeriodValidationItemDto> Items
);

public sealed record PeriodSnapshotDto(
    Guid Id,
    int SnapshotVersion,
    DateTimeOffset GeneratedAt,
    DateTimeOffset SourceCutoffAt,
    decimal GrossRevenue,
    decimal NetRevenue,
    decimal HistoricalCpvCost,
    decimal GrossProfit,
    decimal Ebitda,
    decimal NetProfit,
    decimal FinalBankBalance,
    decimal TotalOverdueReceivables,
    decimal TotalOverduePayables,
    decimal TotalUnreconciledAmount,
    string ReportsArchiveJson,
    string DataHash
);

public sealed record PeriodLogDto(
    Guid Id,
    string Action,
    string PerformedByUserId,
    DateTimeOffset Timestamp,
    FinancialPeriodStatus PreviousStatus,
    FinancialPeriodStatus NewStatus,
    string? DetailsJson
);
