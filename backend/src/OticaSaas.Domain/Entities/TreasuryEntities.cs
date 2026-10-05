using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Snapshot imutável da posição real de caixa/bancos em um determinado instante (CutoffAt / AsOfDate).
/// </summary>
public class TreasuryPositionSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public DateTimeOffset CutoffAt { get; set; } = DateTimeOffset.UtcNow;

    public decimal TotalBankBalance { get; set; }
    public decimal TotalPhysicalCashBalance { get; set; }
    public decimal TotalImmediateAvailability { get; set; }

    public string DataHash { get; set; } = string.Empty;

    // Token para Optimistic Concurrency Control (OCC)
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Política de Caixa Mínimo Operacional e Margens de Alerta.
/// </summary>
public class TreasuryLiquidityPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BankAccountId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public PolicyScope Scope { get; set; } = PolicyScope.BRANCH;
    public PolicyCalculationType CalculationType { get; set; } = PolicyCalculationType.FIXED_AMOUNT;

    public decimal MinimumCashAmount { get; set; }
    public decimal WarningBufferAmount { get; set; }
    public decimal CriticalBufferAmount { get; set; }

    /// <summary>
    /// Percentual aplicado sobre obrigações dos próximos N dias (caso CalculationType = PERCENTAGE_OF_FUTURE_OBLIGATIONS).
    /// </summary>
    public decimal? ObligationPercentage { get; set; }
    public int? ObligationLookaheadDays { get; set; }

    public int PriorityOrder { get; set; } = 1;
    public bool IsActive { get; set; } = true;

    // Token para OCC
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Projeção futura de liquidez por data/horizonte.
/// </summary>
public class TreasuryLiquidityProjection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SnapshotId { get; set; }

    public DateOnly ProjectionDate { get; set; }
    public LiquidityHorizon Horizon { get; set; }

    // Entradas por Confiabilidade
    public decimal ConfirmedInflows { get; set; }
    public decimal HighConfidenceInflows { get; set; }
    public decimal ProbableInflows { get; set; }
    public decimal ScenarioInflows { get; set; }

    // Saídas
    public decimal CommittedOutflows { get; set; }
    public decimal ExpectedOutflows { get; set; }

    // Saldos por Camada de Confiabilidade
    public decimal LiquidityConfirmed { get; set; }
    public decimal LiquidityExpected { get; set; }
    public decimal LiquidityStressed { get; set; }

    public decimal TargetMinimumCash { get; set; }
    public decimal NetDeficitOrSurplus { get; set; }
    public LiquidityStatus Status { get; set; } = LiquidityStatus.HEALTHY;

    // Navigation
    public TreasuryPositionSnapshot? Snapshot { get; set; }
}

/// <summary>
/// Recomendação tática de transferência entre contas/filiais derivada da projeção.
/// NOTA: Apenas sugere; a execução real deve passar pela Governança de Alçadas.
/// </summary>
public class TreasuryTransferRecommendation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    public Guid SourceAccountId { get; set; }
    public Guid DestinationAccountId { get; set; }

    public Guid? SourceBranchId { get; set; }
    public Guid? DestinationBranchId { get; set; }

    public decimal RecommendedAmount { get; set; }
    public DateOnly ExpectedImpactDate { get; set; }

    public string ReasonCode { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;

    public decimal ProjectedDeficitBefore { get; set; }
    public decimal ProjectedDeficitAfter { get; set; }
    public decimal RecommendationScore { get; set; }

    public TransferRecommendationStatus Status { get; set; } = TransferRecommendationStatus.SUGGESTED;

    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewedByUserId { get; set; }

    // Token para OCC
    public byte[] Version { get; set; } = Array.Empty<byte>();
}

/// <summary>
/// Cenário de Estresse de Liquidez efêmero ou versionado.
/// Não altera a posição oficial de tesouraria.
/// </summary>
public class TreasuryStressScenario
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public decimal AcquirerRetentionShockPercent { get; set; }
    public decimal AdditionalDelinquencyShockPercent { get; set; }
    public decimal ExpenseAccelerationPercent { get; set; }

    public bool IsSavedScenario { get; set; } = false;

    // Token para OCC
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
