using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Forecast.Dtos;

public record ForecastCalculationRequestDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    Guid ScenarioId,
    Guid? RevisionId, // Null = simulação efêmera / rascunho
    List<ForecastDriverInputDto>? CustomDrivers = null
);

public record ForecastDriverInputDto(
    ForecastDriverType DriverType,
    DriverValueMode ValueMode,
    decimal NumericValue
);

public record ForecastProjectedLineResultDto(
    int Month,
    Guid? AccountId,
    Guid? CostCenterId,
    decimal ProjectedAccruedGrossRevenue,
    decimal ProjectedAccruedOperatingExpenses,
    decimal ProjectedAccruedNetProfit,
    decimal ProjectedCashInflow,
    decimal ProjectedCashOutflow,
    decimal ProjectedNetCashBalance,
    decimal ProjectedCashShortfall
);

public record ForecastCalculationResultDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    Guid ScenarioId,
    string ScenarioCode,
    string ScenarioTitle,
    ScenarioType ScenarioType,
    Guid? RevisionId,
    int? RevisionNumber,
    ForecastStatus Status,
    bool IsEphemeralSimulation,
    string BaselineDataHash,
    decimal TotalProjectedAccruedRevenue,
    decimal TotalProjectedAccruedExpenses,
    decimal TotalProjectedAccruedNetProfit,
    decimal TotalProjectedCashInflow,
    decimal TotalProjectedCashOutflow,
    decimal TotalProjectedNetCash,
    decimal TotalCashShortfall,
    List<ForecastProjectedLineResultDto> MonthlyLines,
    List<BudgetVsForecastVsActualComparisonDto> Comparison
);

public record BudgetVsForecastVsActualComparisonDto(
    int Month,
    decimal BudgetedAmount,
    decimal AccruedActualAmount,
    decimal AccruedForecastAmount,
    decimal AccruedVarianceAmount,
    decimal CashActualAmount,
    decimal CashForecastAmount,
    decimal CashVarianceAmount
);
