using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Treasury.Dtos;

public record TreasuryLiquidityCalculationRequestDto(
    Guid TenantId,
    Guid? BranchId,
    DateOnly AsOfDate,
    int ProjectionDays = 90,
    Guid? BaseSnapshotId = null,
    TreasuryStressRequestDto? StressRequest = null
);

public record TreasuryStressRequestDto(
    decimal AcquirerRetentionShockPercent = 0m,
    decimal AdditionalDelinquencyShockPercent = 0m,
    decimal ExpenseAccelerationPercent = 0m
);

public record TreasuryDailyLiquidityPointDto(
    DateOnly Date,
    int DayIndex,
    LiquidityHorizon Horizon,
    decimal OpeningBalance,
    decimal ConfirmedInflows,
    decimal HighConfidenceInflows,
    decimal ProbableInflows,
    decimal ScenarioInflows,
    decimal CommittedOutflows,
    decimal ExpectedOutflows,
    decimal LiquidityConfirmed,
    decimal LiquidityExpected,
    decimal LiquidityStressed,
    decimal TargetMinimumCash,
    decimal NetDeficitOrSurplus,
    LiquidityStatus Status
);

public record TreasuryTransferRecommendationResultDto(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Guid? SourceBranchId,
    Guid? DestinationBranchId,
    decimal RecommendedAmount,
    DateOnly ExpectedImpactDate,
    string ReasonCode,
    string Explanation,
    decimal ProjectedDeficitBefore,
    decimal ProjectedDeficitAfter,
    decimal RecommendationScore,
    TransferRecommendationStatus Status
);

public record TreasuryLiquidityEngineResultDto(
    Guid TenantId,
    Guid? BranchId,
    DateOnly AsOfDate,
    DateTimeOffset CutoffAt,
    string SnapshotDataHash,
    decimal CurrentBankBalance,
    decimal CurrentPhysicalCashBalance,
    decimal CurrentImmediateAvailability,
    decimal EffectiveMinimumCashPolicy,
    List<TreasuryDailyLiquidityPointDto> DailyCurve,
    List<TreasuryTransferRecommendationResultDto> Recommendations,
    bool IsStressSimulation
);

public record TreasuryProjectionVsActualComparisonDto(
    DateOnly TargetDate,
    decimal ProjectedLiquidityExpected,
    decimal ActualRealizedBalance,
    decimal VarianceAmount,
    decimal VariancePercent
);
