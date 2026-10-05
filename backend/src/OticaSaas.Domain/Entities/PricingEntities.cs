using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Política Comercial de Precificação e Margem Mínima (Raiz Lógica).
/// </summary>
public class CommercialPricingPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = "1.0";
    public PricingScope Scope { get; set; } = PricingScope.TENANT;
    public int Priority { get; set; } = 100;

    public decimal MinimumContributionPercent { get; set; } = 20.00m;
    public decimal MinimumContributionAmount { get; set; } = 0.00m;
    public decimal MaximumAutomaticDiscountPercent { get; set; } = 15.00m;
    public decimal MaximumAutomaticDiscountAmount { get; set; } = 500.00m;

    public bool AllowBelowCost { get; set; } = false;
    public bool RequiresApprovalBelowMargin { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<CommercialPricingPolicyRevision> Revisions { get; set; } = new List<CommercialPricingPolicyRevision>();
    public ICollection<ProductPricingRule> ProductRules { get; set; } = new List<ProductPricingRule>();
}

/// <summary>
/// Revisão Imutável da Política de Pricing para Auditoria e Reprodutibilidade.
/// </summary>
public class CommercialPricingPolicyRevision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid PolicyId { get; set; }

    public string RevisionVersion { get; set; } = "1.0";
    public string ConfigurationJson { get; set; } = "{}";
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveTo { get; set; }

    // Navigation
    public CommercialPricingPolicy? Policy { get; set; }
}

/// <summary>
/// Regra de Precificação por Marca, Categoria ou Produto/SKU Específico.
/// </summary>
public class ProductPricingRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CommercialPricingPolicyId { get; set; }

    public PricingScope Scope { get; set; } = PricingScope.PRODUCT;
    public string TargetEntityId { get; set; } = string.Empty; // ex: ProductId, BrandId, CategoryId
    public PricingLineType LineType { get; set; } = PricingLineType.PRODUCT;

    public decimal TargetMarkupPercent { get; set; } = 100.00m;
    public decimal MinimumMarginPercent { get; set; } = 25.00m;
    public decimal MaxDiscountPercent { get; set; } = 10.00m;

    // Navigation
    public CommercialPricingPolicy? Policy { get; set; }
}

/// <summary>
/// Snapshot Imutável de Decisão Comercial de Pricing (Congelado em Alçadas ou Vendas).
/// </summary>
public class PricingDecisionSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? SaleDraftId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid PolicyRevisionId { get; set; }

    public PricingSnapshotType SnapshotType { get; set; } = PricingSnapshotType.APPROVAL_REQUESTED;
    public PricingDecision Decision { get; set; } = PricingDecision.APPROVED;
    public PricingReasonCode ReasonCode { get; set; } = PricingReasonCode.WITHIN_POLICY;

    public decimal GrossListPrice { get; set; }
    public decimal CommercialDiscountAmount { get; set; }
    public decimal NetSellingPrice { get; set; }

    public decimal EstimatedCostBasis { get; set; }
    public decimal EstimatedTaxes { get; set; }
    public decimal EstimatedCommission { get; set; }
    public decimal EstimatedPaymentCosts { get; set; }

    public decimal ProjectedContributionAmount { get; set; }
    public decimal ProjectedMarginPercent { get; set; }

    public decimal MaximumAllowedDiscountAmount { get; set; }
    public decimal MaximumAllowedDiscountPercent { get; set; }

    public string InputHash { get; set; } = string.Empty; // SHA-256 da condição econômica
    public Guid? ApprovalRequestId { get; set; }

    public DateTimeOffset EvaluatedAt { get; set; } = DateTimeOffset.UtcNow;
    public byte[] Version { get; set; } = Array.Empty<byte>();

    // Navigation
    public ICollection<PricingCostBasisSnapshot> CostBasisSnapshots { get; set; } = new List<PricingCostBasisSnapshot>();
}

/// <summary>
/// Snapshot da Base de Custos das Linhas do Carrinho (Armação, Lente, Laboratório).
/// </summary>
public class PricingCostBasisSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid PricingDecisionSnapshotId { get; set; }

    public PricingLineType LineType { get; set; } = PricingLineType.PRODUCT;
    public string ItemId { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;

    public decimal UnitGrossPrice { get; set; }
    public decimal AllocatedDiscountAmount { get; set; }
    public decimal UnitNetPrice { get; set; }

    public decimal UnitCostBasis { get; set; }
    public PricingCostBasisType CostBasisType { get; set; } = PricingCostBasisType.LAST_ACQUISITION_COST;

    // Navigation
    public PricingDecisionSnapshot? DecisionSnapshot { get; set; }
}

/// <summary>
/// Snapshot Pós-Venda de Conciliação e Rentabilidade Realizada (Margem Projetada vs Realizada).
/// </summary>
public class SaleProfitabilitySnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    public Guid PricingDecisionSnapshotId { get; set; }

    public decimal RealizedNetSellingPrice { get; set; }
    public decimal RealizedHistoricalCogs { get; set; }
    public decimal RealizedTaxes { get; set; }
    public decimal RealizedCommission { get; set; }
    public decimal RealizedPaymentCosts { get; set; }

    public decimal RealizedContributionAmount { get; set; }
    public decimal RealizedMarginPercent { get; set; }

    public decimal MarginVarianceAmount { get; set; }
    public decimal MarginVariancePercent { get; set; }

    public DateTimeOffset FinalizedAt { get; set; } = DateTimeOffset.UtcNow;
}
