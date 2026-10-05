using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Perfil de Valor e Rentabilidade do Cliente (Cache / Estado Atual).
/// </summary>
public class CustomerClvProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Contribuição Líquida Real Histórica (Receita Líquida - CMV Histórico - Devoluções - Perdas Efetivas).
    /// </summary>
    public decimal HistoricalNetContribution { get; set; }

    /// <summary>
    /// Valor Projetado de Vida do Cliente (Projected CLV).
    /// </summary>
    public decimal ProjectedClv { get; set; }

    public int RfmRecencyScore { get; set; } = 3;
    public int RfmFrequencyScore { get; set; } = 3;
    public int RfmMonetaryScore { get; set; } = 3;
    public RfmSegment Segment { get; set; } = RfmSegment.NEW_CUSTOMER;

    public decimal NetProfitMarginPercent { get; set; }
    public ClvConfidence ConfidenceLevel { get; set; } = ClvConfidence.MEDIUM;

    public DateTimeOffset LastCalculatedAt { get; set; } = DateTimeOffset.UtcNow;
    public int Version { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ICollection<CustomerClvSnapshot> Snapshots { get; set; } = new List<CustomerClvSnapshot>();
    public ICollection<CustomerLifecycleOpportunity> Opportunities { get; set; } = new List<CustomerLifecycleOpportunity>();
}

/// <summary>
/// Snapshot Imutável e Auditável do Cálculo de CLV e RFM do Cliente.
/// </summary>
public class CustomerClvSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ClvProfileId { get; set; }

    public decimal HistoricalNetContribution { get; set; }
    public decimal ProjectedClv { get; set; }

    public int RfmRecencyScore { get; set; }
    public int RfmFrequencyScore { get; set; }
    public int RfmMonetaryScore { get; set; }
    public RfmSegment Segment { get; set; }

    public string CalculationVersion { get; set; } = "v1.0-REVENUE-REALIZED";
    public string InputsSnapshotJson { get; set; } = "{}";
    public string DataHash { get; set; } = string.Empty;

    public DateTimeOffset CalculatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset DataCutoffAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public CustomerClvProfile? Profile { get; set; }
}

/// <summary>
/// Política Lógica Versionada de Segmentação RFM por Tenant.
/// </summary>
public class CustomerSegmentationPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = "1.0";
    public SegmentationMethod Method { get; set; } = SegmentationMethod.FIXED_THRESHOLDS;

    public bool IsActive { get; set; } = true;
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<RfmSegmentRule> Rules { get; set; } = new List<RfmSegmentRule>();
}

/// <summary>
/// Regra Auditável de Mapeamento entre Notas R-F-M e o Segmento Resultante.
/// </summary>
public class RfmSegmentRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid SegmentationPolicyId { get; set; }

    public int MinRecencyScore { get; set; }
    public int MaxRecencyScore { get; set; }
    public int MinFrequencyScore { get; set; }
    public int MaxFrequencyScore { get; set; }
    public int MinMonetaryScore { get; set; }
    public int MaxMonetaryScore { get; set; }

    public RfmSegment TargetSegment { get; set; }

    // Navigation
    public CustomerSegmentationPolicy? Policy { get; set; }
}

/// <summary>
/// Oportunidade Comercial do Ciclo de Vida do Cliente (Máquina de Estados & Atribuição de Conversão).
/// </summary>
public class CustomerLifecycleOpportunity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ClvProfileId { get; set; }

    public OpportunityType OpportunityType { get; set; }
    public OpportunityStatus Status { get; set; } = OpportunityStatus.OPEN;
    public int PriorityScore { get; set; } = 100;

    public string SourceEntityId { get; set; } = string.Empty; // ex: Id da Receita Óptica ou Pedido
    public string IdempotencyKey { get; set; } = string.Empty;

    public string? AssignedToUserId { get; set; }
    public DateTimeOffset DetectedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset RecommendedActionAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? ContactedAt { get; set; }

    public Guid? ConvertedSaleId { get; set; }
    public decimal? ConvertedRevenueAmount { get; set; }
    public DateTimeOffset? ConvertedAt { get; set; }

    public string? DismissReason { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();

    // Navigation
    public CustomerClvProfile? Profile { get; set; }
}

/// <summary>
/// Política de Benefícios e Programa de Fidelização Condicionado à Rentabilidade Real.
/// </summary>
public class LoyaltyRewardPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public decimal MinimumHistoricalContribution { get; set; } = 1000.00m;
    public decimal MinimumNetMarginPercent { get; set; } = 15.00m;
    public decimal MaxOverdueAmountAllowed { get; set; } = 0.00m;

    public decimal MaxDiscountPercentGranted { get; set; } = 10.00m;
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
