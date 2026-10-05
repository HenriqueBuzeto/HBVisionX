using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Clv.Dtos;

public record CustomerClvEvaluationRequestDto(
    Guid TenantId,
    Guid CustomerId,
    DateOnly AsOfDate
);

public record CustomerClvEvaluationResultDto(
    Guid CustomerId,
    decimal HistoricalNetContribution,
    decimal ProjectedClv,
    int RfmRecencyScore,
    int RfmFrequencyScore,
    int RfmMonetaryScore,
    RfmSegment Segment,
    decimal NetProfitMarginPercent,
    ClvConfidence ConfidenceLevel,
    string DataHash,
    DateTimeOffset CalculatedAt
);

public record RfmCalculationResultDto(
    int RecencyScore,
    int FrequencyScore,
    int MonetaryScore,
    RfmSegment ResolvedSegment,
    string PolicyVersion
);

public record ClvProjectionResultDto(
    decimal ProjectedClv,
    int ProjectionHorizonMonths,
    decimal ExpectedAverageTicket,
    decimal ExpectedPurchaseFrequency,
    decimal ExpectedNetMarginPercent,
    decimal RetentionProbability,
    ClvConfidence Confidence,
    string CalculationVersion
);

public record LifecycleOpportunityCreateDto(
    Guid TenantId,
    Guid CustomerId,
    OpportunityType OpportunityType,
    string SourceEntityId,
    string CycleKey,
    int PriorityScore = 100,
    int ExpirationDays = 30
);

public record LifecycleOpportunitySummaryDto(
    Guid OpportunityId,
    Guid CustomerId,
    OpportunityType OpportunityType,
    OpportunityStatus Status,
    int PriorityScore,
    string SourceEntityId,
    DateTimeOffset DetectedAt,
    DateTimeOffset RecommendedActionAt
);
