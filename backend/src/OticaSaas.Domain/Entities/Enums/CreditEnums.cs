using System;

namespace OticaSaas.Domain.Entities.Enums;

/// <summary>
/// Decisão de crédito retornada pelo motor de avaliação.
/// </summary>
public enum CreditDecision
{
    APPROVED = 1,
    BLOCKED = 2,
    REQUIRES_APPROVAL = 3,
    MANUAL_REVIEW = 4
}

/// <summary>
/// Status da reserva transacional de crédito.
/// </summary>
public enum CreditReservationStatus
{
    ACTIVE = 1,
    CONVERTED = 2,
    RELEASED = 3,
    EXPIRED = 4,
    CANCELLED = 5
}

/// <summary>
/// Códigos de motivo explicáveis para decisões de crédito.
/// </summary>
public enum CreditReasonCode
{
    LIMIT_EXCEEDED = 1,
    CRITICAL_OVERDUE = 2,
    CREDIT_SUSPENDED = 3,
    CREDIT_BLOCKED = 4,
    LOW_SCORE = 5,
    HIGH_UTILIZATION = 6,
    POLICY_REVIEW_REQUIRED = 7,
    AVAILABLE_CREDIT_SUFFICIENT = 8
}

/// <summary>
/// Classe de risco comportamental do cliente.
/// </summary>
public enum CreditRiskClass
{
    LOW = 1,
    MEDIUM = 2,
    HIGH = 3,
    CRITICAL = 4
}

/// <summary>
/// Status do cadastro de crédito do cliente.
/// </summary>
public enum CreditStatus
{
    ACTIVE = 1,
    BLOCKED = 2,
    SUSPENDED = 3,
    UNDER_REVIEW = 4
}

/// <summary>
/// Motivo de recálculo ou avaliação de crédito.
/// </summary>
public enum CreditEvaluationReason
{
    PERIODIC_RECALCULATION = 1,
    MANUAL_OVERRIDE = 2,
    DELINQUENCY_TRIGGER = 3,
    NEW_ORDER = 4
}
