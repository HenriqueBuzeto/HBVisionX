using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Orçamento Lógico por Tenant, Exercício e Filial (BranchId = null indica Orçamento Corporativo Consolidado do Tenant).
/// </summary>
public class FinancialBudget
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    
    /// <summary>
    /// Filial do orçamento. Se null, representa o Orçamento Corporativo Consolidado do Tenant (não dinâmico).
    /// </summary>
    public Guid? BranchId { get; set; }
    public int FiscalYear { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Status global do orçamento lógico.
    /// </summary>
    public BudgetStatus Status { get; set; } = BudgetStatus.DRAFT;

    /// <summary>
    /// Token para Optimistic Concurrency Control (OCC).
    /// </summary>
    public byte[] Version { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public ICollection<FinancialBudgetRevision> Revisions { get; set; } = new List<FinancialBudgetRevision>();
    public ICollection<BudgetAlertPolicy> AlertPolicies { get; set; } = new List<BudgetAlertPolicy>();
}

/// <summary>
/// Versão/Revisão Operacional de Primeira Classe do Orçamento.
/// Cada revisão contém suas próprias linhas orçamentárias imutáveis após aprovação.
/// </summary>
public class FinancialBudgetRevision
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BudgetId { get; set; }
    
    /// <summary>
    /// Número sequencial da revisão (1, 2, 3...).
    /// </summary>
    public int RevisionNumber { get; set; }
    
    public string Title { get; set; } = string.Empty;
    public string? ChangeReason { get; set; }
    public BudgetStatus Status { get; set; } = BudgetStatus.DRAFT;

    /// <summary>
    /// Indica se esta é a revisão atualmente ATIVA para o escopo/exercício.
    /// Apenas uma revisão pode estar ACTIVE por orçamento.
    /// </summary>
    public bool IsActive { get; set; } = false;

    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Snapshot JSON auditável da revisão no momento de aprovação/congelamento.
    /// </summary>
    public string? SnapshotJson { get; set; }

    /// <summary>
    /// Token para Optimistic Concurrency Control (OCC).
    /// </summary>
    public byte[] Version { get; set; } = Array.Empty<byte>();

    // Navigation Properties
    public FinancialBudget? Budget { get; set; }
    public ICollection<FinancialBudgetLine> Lines { get; set; } = new List<FinancialBudgetLine>();
}

/// <summary>
/// Linha Orçamentária pertencente à Revisão (RevisionId), garantindo isolamento entre revisões.
/// </summary>
public class FinancialBudgetLine
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid RevisionId { get; set; }

    /// <summary>
    /// Mês da competência/caixa (1 a 12).
    /// </summary>
    public int Month { get; set; }

    public Guid? AccountId { get; set; }
    public Guid? CostCenterId { get; set; }

    public BudgetNature Nature { get; set; } = BudgetNature.EXPENSE;
    public decimal BudgetedAmount { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public FinancialBudgetRevision? Revision { get; set; }
}

/// <summary>
/// Política de Alertas Orçamentários.
/// </summary>
public class BudgetAlertPolicy
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BudgetId { get; set; }

    public Guid? AccountId { get; set; }
    public Guid? CostCenterId { get; set; }

    public EvaluationBasis EvaluationBasis { get; set; } = EvaluationBasis.COMMITTED_PLUS_ACCRUED;
    public decimal ThresholdPercentage { get; set; } = 100.0m;
    public AlertSeverity Severity { get; set; } = AlertSeverity.WARNING;
    public AlertDirection Direction { get; set; } = AlertDirection.OVER_BUDGET;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public FinancialBudget? Budget { get; set; }
}

/// <summary>
/// Registro auditável de disparo de alertas orçamentários.
/// </summary>
public class BudgetAlertLog
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PolicyId { get; set; }
    public Guid BudgetId { get; set; }
    public Guid RevisionId { get; set; }

    public int Month { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CostCenterId { get; set; }

    public decimal BudgetedAmount { get; set; }
    public decimal EvaluatedAmount { get; set; }
    public decimal DeviationPercentage { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Message { get; set; } = string.Empty;

    public DateTime TriggeredAt { get; set; } = DateTime.UtcNow;
    public bool Acknowledged { get; set; } = false;
    public Guid? AcknowledgedByUserId { get; set; }
    public DateTime? AcknowledgedAt { get; set; }

    // Navigation Properties
    public BudgetAlertPolicy? Policy { get; set; }
}
