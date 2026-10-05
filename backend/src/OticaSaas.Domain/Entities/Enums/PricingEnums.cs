using System;

namespace OticaSaas.Domain.Entities.Enums;

/// <summary>
/// Decisão de Pricing quanto à condição comercial.
/// </summary>
public enum PricingDecision
{
    APPROVED = 1,
    WARNING = 2,
    REQUIRES_APPROVAL = 3,
    BELOW_COST_REQUIRES_HIGH_APPROVAL = 4,
    BLOCKED = 5
}

/// <summary>
/// Códigos de razão/motivo da decisão de Pricing.
/// </summary>
public enum PricingReasonCode
{
    WITHIN_POLICY = 1,
    MINIMUM_MARGIN_VIOLATED = 2,
    DISCOUNT_LIMIT_EXCEEDED = 3,
    BELOW_COST = 4,
    NEGATIVE_CONTRIBUTION = 5,
    COST_BASIS_UNAVAILABLE = 6,
    POLICY_NOT_FOUND = 7,
    APPROVAL_STALE = 8
}

/// <summary>
/// Escopo e precedência da Política de Pricing.
/// </summary>
public enum PricingScope
{
    PRODUCT = 1,
    BRAND = 2,
    CATEGORY = 3,
    BRANCH = 4,
    TENANT = 5
}

/// <summary>
/// Tipo da fonte da base de custos de precificação (Pricing Cost Basis).
/// </summary>
public enum PricingCostBasisType
{
    SPECIFIC_ITEM_COST = 1,
    FIFO_CURRENT_LAYER = 2,
    CURRENT_WEIGHTED_COST = 3,
    LAST_ACQUISITION_COST = 4,
    LAB_QUOTED_COST = 5,
    STANDARD_COST = 6
}

/// <summary>
/// Tipo da linha/item sendo precificado (Armação, Lente, Serviço, etc.).
/// </summary>
public enum PricingLineType
{
    PRODUCT = 1,
    FRAME = 2,
    LENS = 3,
    LENS_TREATMENT = 4,
    LAB_SERVICE = 5,
    SERVICE = 6,
    ADDON = 7,
    BUNDLE = 8
}

/// <summary>
/// Tipo de snapshot gravado auditavelmente.
/// </summary>
public enum PricingSnapshotType
{
    APPROVAL_REQUESTED = 1,
    APPROVED = 2,
    REJECTED = 3,
    SALE_FINALIZED = 4
}
