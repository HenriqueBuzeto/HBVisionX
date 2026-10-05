using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Perfil Principal de Crédito do Cliente no Tenant (Escopo Corporativo Tenant-Wide).
/// </summary>
public class CustomerCreditProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    public decimal ApprovedCreditLimit { get; set; }
    
    /// <summary>
    /// Exposição em Aberto (Cache de alta performance derivada de Recebíveis).
    /// </summary>
    public decimal CachedCurrentExposure { get; set; }

    /// <summary>
    /// Exposição Reservada Temporária (Cache de alta performance derivado de Reservas Ativas).
    /// </summary>
    public decimal CachedReservedExposure { get; set; }

    public int Score { get; set; } = 500;
    public string ModelVersion { get; set; } = "v1.0";
    public CreditRiskClass RiskClass { get; set; } = CreditRiskClass.MEDIUM;
    public CreditStatus Status { get; set; } = CreditStatus.ACTIVE;

    public DateTimeOffset? LastEvaluatedAt { get; set; }
    public DateTimeOffset? NextReviewDueDate { get; set; }

    // Token para Optimistic Concurrency Control (OCC)
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ICollection<CustomerCreditLimitRevision> LimitRevisions { get; set; } = new List<CustomerCreditLimitRevision>();
    public ICollection<CustomerCreditScoreLog> ScoreLogs { get; set; } = new List<CustomerCreditScoreLog>();
    public ICollection<CustomerCreditReservation> Reservations { get; set; } = new List<CustomerCreditReservation>();
}

/// <summary>
/// Política de Crédito Versionada por Tenant.
/// Contém EffectiveFrom / EffectiveTo para auditoria da regra vigente em cada momento.
/// </summary>
public class CustomerCreditPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = "1.0";

    public DateTimeOffset EffectiveFrom { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EffectiveTo { get; set; }

    public int MaxOverdueDaysBeforeBlock { get; set; } = 15;
    public decimal MaxOverdueAmountBeforeBlock { get; set; } = 100.00m;
    public decimal MaxUtilizationPercent { get; set; } = 100.00m;

    public int MinScoreForAutomaticApproval { get; set; } = 600;
    public int ManualReviewScoreThreshold { get; set; } = 400;

    public decimal DefaultCreditLimit { get; set; } = 1000.00m;
    public decimal MaximumAutomaticLimit { get; set; } = 5000.00m;
    public int ReviewIntervalDays { get; set; } = 90;

    public bool AllowExceptionRequest { get; set; } = true;
    public int PriorityOrder { get; set; } = 1;
    public bool IsActive { get; set; } = true;

    // Token para OCC
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Histórico Imutável (Append-Only) de Revisões de Limite de Crédito.
/// </summary>
public class CustomerCreditLimitRevision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CreditProfileId { get; set; }

    public decimal PreviousLimit { get; set; }
    public decimal NewLimit { get; set; }
    public string ChangeReason { get; set; } = string.Empty;
    public string Origin { get; set; } = "SYSTEM";

    public Guid? ApprovalRequestId { get; set; }
    public string? ApprovedByUserId { get; set; }
    public DateTimeOffset EffectiveAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public CustomerCreditProfile? CreditProfile { get; set; }
}

/// <summary>
/// Log Auditável de Scoring com Explicabilidade e ModelVersion.
/// </summary>
public class CustomerCreditScoreLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CreditProfileId { get; set; }

    public int PreviousScore { get; set; }
    public int NewScore { get; set; }
    public CreditRiskClass RiskClass { get; set; }
    public string ModelVersion { get; set; } = "v1.0";

    public string InputsSnapshotJson { get; set; } = "{}";
    public string FactorsJson { get; set; } = "{}";
    public string EvaluationReason { get; set; } = string.Empty;

    public DateTimeOffset EvaluatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public CustomerCreditProfile? CreditProfile { get; set; }
}

/// <summary>
/// Reserva Transacional de Crédito Anti-Overbooking (Venda no PDV).
/// Possui unicidade por TenantId + IdempotencyKey e vínculo com SaleId/DraftId.
/// </summary>
public class CustomerCreditReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid CreditProfileId { get; set; }

    public string SaleDraftId { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;

    public decimal ReservedAmount { get; set; }
    public CreditReservationStatus Status { get; set; } = CreditReservationStatus.ACTIVE;

    public DateTimeOffset ReservedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConvertedAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }

    public Guid? ConvertedReceivableId { get; set; }
    public Guid? ApprovalRequestId { get; set; }

    // Token para OCC
    public byte[] Version { get; set; } = Array.Empty<byte>();

    // Navigation
    public CustomerCreditProfile? CreditProfile { get; set; }
}
