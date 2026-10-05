using System;

namespace OticaSaas.Domain.Entities.Enums;

/// <summary>
/// Segmentos comportamentais RFM da carteira de clientes.
/// </summary>
public enum RfmSegment
{
    CHAMPION = 1,
    LOYAL = 2,
    POTENTIAL_LOYALIST = 3,
    NEW_CUSTOMER = 4,
    NEEDS_ATTENTION = 5,
    AT_RISK = 6,
    CHURN_RISK = 7,
    LOST = 8
}

/// <summary>
/// Tipos de oportunidades comerciais e de relacionamento no ciclo de vida do cliente.
/// </summary>
public enum OpportunityType
{
    OPTICAL_REVIEW_DUE = 1,
    CONTACT_LENS_REPLENISHMENT = 2,
    FRAME_REPURCHASE_WINDOW = 3,
    CHURN_RECOVERY = 4,
    POST_PURCHASE_FOLLOWUP = 5,
    HIGH_VALUE_UPSELL = 6
}

/// <summary>
/// Status da oportunidade comercial.
/// </summary>
public enum OpportunityStatus
{
    OPEN = 1,
    ASSIGNED = 2,
    IN_PROGRESS = 3,
    CONTACTED = 4,
    CONVERTED = 5,
    DISMISSED = 6,
    EXPIRED = 7
}

/// <summary>
/// Metodologia de cálculo e notas de segmentação RFM.
/// </summary>
public enum SegmentationMethod
{
    QUANTILE = 1,
    FIXED_THRESHOLDS = 2
}

/// <summary>
/// Nível de confiança na projeção de CLV do cliente.
/// </summary>
public enum ClvConfidence
{
    LOW = 1,
    MEDIUM = 2,
    HIGH = 3
}
