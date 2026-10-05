using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Credit.Dtos;

public record CustomerCreditEvaluationRequestDto(
    Guid TenantId,
    Guid CustomerId,
    Guid? BranchId,
    decimal RequestedCreditAmount,
    string PaymentMethodCode, // "CARNE_PROPRIO", "BOLETO_FATURADO", "PIX", "CARTAO_CREDITO"
    string SaleDraftId,
    string IdempotencyKey
);

public record CustomerCreditEvaluationResultDto(
    CreditDecision Decision,
    List<CreditReasonCode> ReasonCodes,
    decimal ApprovedLimit,
    decimal CurrentExposure,
    decimal ReservedExposure,
    decimal AvailableCredit,
    decimal RequestedCreditAmount,
    decimal ProjectedExposure,
    decimal ExcessAmount,
    int Score,
    CreditRiskClass RiskClass,
    string PolicyVersion,
    bool RequiresApproval
);

public record CreditScoreCalculationResultDto(
    int Score,
    CreditRiskClass RiskClass,
    string ModelVersion,
    decimal OnTimePaymentRate,
    decimal AverageDelayDays,
    decimal MaxDelayDays,
    decimal OverdueAmount,
    decimal UtilizationRate,
    List<string> PositiveFactors,
    List<string> NegativeFactors
);

public record CreditReservationRequestDto(
    Guid TenantId,
    Guid CustomerId,
    Guid? BranchId,
    decimal Amount,
    string SaleDraftId,
    string IdempotencyKey,
    int ExpirationMinutes = 15
);

public record CreditReservationResultDto(
    Guid ReservationId,
    Guid CustomerId,
    decimal ReservedAmount,
    CreditReservationStatus Status,
    DateTimeOffset ReservedAt,
    DateTimeOffset ExpiresAt,
    bool IsReusedExisting
);
