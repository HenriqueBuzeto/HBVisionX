using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Budget.Dtos;

public sealed record BudgetCalculationRequestDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    int? Month, // Null = full fiscal year (months 1..12)
    Guid? AccountId,
    Guid? CostCenterId,
    EvaluationBasis Basis = EvaluationBasis.ACCRUED
);

public sealed record BudgetActualCalculationResultDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    int? Month,
    Guid RevisionId,
    int RevisionNumber,
    decimal BudgetedAmount,
    decimal AccruedAmount,
    decimal CashAmount,
    decimal OpenCommitmentAmount,
    decimal AvailableBalanceAmount,
    decimal ForecastAmount,
    string ForecastMethod,
    string ForecastSource,
    EvaluationBasis Basis,
    IReadOnlyList<BudgetAlertEvaluationDto> EvaluatedAlerts
);

public sealed record BudgetAlertEvaluationDto(
    Guid PolicyId,
    string PolicyName,
    AlertSeverity Severity,
    AlertDirection Direction,
    decimal TargetAmount,
    decimal ActualAmount,
    decimal DeviationAmount,
    decimal DeviationPercent,
    bool IsTriggered,
    string Message
);

public sealed record BudgetComparisonLineDto(
    int Month,
    Guid? AccountId,
    string AccountName,
    Guid? CostCenterId,
    string CostCenterName,
    BudgetNature Nature,
    decimal BudgetedAmount,
    decimal AccruedAmount,
    decimal CashAmount,
    decimal OpenCommitmentAmount,
    decimal AvailableBalanceAmount,
    decimal ForecastAmount
);
