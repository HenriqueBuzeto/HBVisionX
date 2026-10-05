using System;

namespace OticaSaas.Domain.Entities.Enums;

/// <summary>
/// Grau de confiabilidade das entradas de caixa para projeção de liquidez.
/// </summary>
public enum InflowReliabilityClass
{
    CONFIRMED = 1,
    HIGH_CONFIDENCE = 2,
    PROBABLE = 3,
    SCENARIO_ONLY = 4
}

/// <summary>
/// Horizontes táticos de análise de liquidez de tesouraria.
/// </summary>
public enum LiquidityHorizon
{
    D1 = 1,
    D7 = 7,
    D15 = 15,
    D30 = 30,
    D60 = 60,
    D90 = 90
}

/// <summary>
/// Diagnóstico de saúde da liquidez projetada.
/// </summary>
public enum LiquidityStatus
{
    HEALTHY = 1,
    WARNING = 2,
    DEFICIT = 3,
    CRITICAL = 4
}

/// <summary>
/// Escopo de aplicação da política de caixa mínimo operacional.
/// </summary>
public enum PolicyScope
{
    TENANT_CORPORATE = 1,
    BRANCH = 2,
    BANK_ACCOUNT = 3
}

/// <summary>
/// Tipo de cálculo para determinação do caixa mínimo.
/// </summary>
public enum PolicyCalculationType
{
    FIXED_AMOUNT = 1,
    PERCENTAGE_OF_FUTURE_OBLIGATIONS = 2
}

/// <summary>
/// Status da recomendação tática de transferência entre contas/filiais.
/// </summary>
public enum TransferRecommendationStatus
{
    SUGGESTED = 1,
    APPROVAL_REQUIRED = 2,
    APPROVED = 3,
    EXECUTED = 4,
    CANCELLED = 5,
    REJECTED = 6
}
