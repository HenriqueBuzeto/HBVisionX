using System;
using System.Collections.Generic;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Política Lógica de Cobrança por Tenant.
/// </summary>
public class CollectionPolicy : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }

    public string PolicyName { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = "1.0";

    public int PromiseGraceDays { get; set; } = 1;
    public SuppressionLevel DefaultPromiseSuppression { get; set; } = SuppressionLevel.AGGRESSIVE_ACTIONS;

    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<CollectionRule> Rules { get; set; } = new List<CollectionRule>();
}

/// <summary>
/// Regra de Disparo por Condição de Aging (D-3, D+1, D+7, etc.).
/// </summary>
public class CollectionRule : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CollectionPolicyId { get; set; }

    public int OffsetDays { get; set; } // -3 para D-3, 7 para D+7
    public string RuleName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // Navigation
    public CollectionPolicy? Policy { get; set; }
    public ICollection<CollectionActionDefinition> ActionDefinitions { get; set; } = new List<CollectionActionDefinition>();
}

/// <summary>
/// Definição da Ação Decorrente da Regra (Email, WhatsApp, Tarefa, Bloqueio, etc.).
/// </summary>
public class CollectionActionDefinition : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CollectionRuleId { get; set; }

    public CollectionActionType ActionType { get; set; }
    public string MessageTemplate { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;

    // Navigation
    public CollectionRule? Rule { get; set; }
}

/// <summary>
/// Caso Operacional de Cobrança do Cliente no ERP.
/// </summary>
public class CollectionCase : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? BranchId { get; set; }

    public decimal TotalOutstanding { get; set; }
    public decimal TotalOverdue { get; set; }
    public int OldestOverdueDays { get; set; }

    public CollectionCaseStatus Status { get; set; } = CollectionCaseStatus.OPEN;
    public string? AssignedCollectorUserId { get; set; }

    public DateTimeOffset? NextActionAt { get; set; }
    public DateTimeOffset? LastActionAt { get; set; }
    public bool HasActivePromise { get; set; } = false;

    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ICollection<CollectionCaseReceivable> Receivables { get; set; } = new List<CollectionCaseReceivable>();
    public ICollection<CollectionAction> Actions { get; set; } = new List<CollectionAction>();
}

/// <summary>
/// Títulos vinculados ao Caso Operacional de Cobrança.
/// </summary>
public class CollectionCaseReceivable : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CollectionCaseId { get; set; }
    public Guid ReceivableId { get; set; }

    public decimal OutstandingAmount { get; set; }
    public DateOnly DueDate { get; set; }

    // Navigation
    public CollectionCase? CollectionCase { get; set; }
}

/// <summary>
/// Registro Idempotente da Ação de Cobrança Decidida.
/// </summary>
public class CollectionAction : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CollectionCaseId { get; set; }
    public Guid? ReceivableId { get; set; }
    public Guid ActionDefinitionId { get; set; }

    public CollectionActionType ActionType { get; set; }
    public CollectionActionStatus Status { get; set; } = CollectionActionStatus.PENDING;
    public string IdempotencyKey { get; set; } = string.Empty;

    public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExecutedAt { get; set; }

    // Navigation
    public CollectionCase? CollectionCase { get; set; }
    public ICollection<CollectionDeliveryAttempt> DeliveryAttempts { get; set; } = new List<CollectionDeliveryAttempt>();
}

/// <summary>
/// Tentativa Concreta de Entrega por Provedor de Comunicação.
/// </summary>
public class CollectionDeliveryAttempt : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CollectionActionId { get; set; }

    public string Channel { get; set; } = string.Empty;
    public string MaskedRecipient { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string? ProviderMessageId { get; set; }

    public int AttemptNumber { get; set; } = 1;
    public string Status { get; set; } = "PENDING";
    public string? ErrorCode { get; set; }

    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }

    // Navigation
    public CollectionAction? Action { get; set; }
}

/// <summary>
/// Promessa de Pagamento Registrada para a Dívida.
/// </summary>
public class PaymentPromise : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CollectionCaseId { get; set; }

    public decimal OriginalOutstandingAmount { get; set; }
    public decimal PromisedAmount { get; set; }
    public DateOnly PromisedDate { get; set; }

    public PaymentPromiseStatus Status { get; set; } = PaymentPromiseStatus.PENDING;
    public SuppressionLevel SuppressionLevel { get; set; } = SuppressionLevel.AGGRESSIVE_ACTIONS;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTimeOffset? HonoredAt { get; set; }
    public DateTimeOffset? BrokenAt { get; set; }
    public string? CancellationReason { get; set; }

    public int Version { get; set; } = 1;

    // Navigation
    public CollectionCase? CollectionCase { get; set; }
    public ICollection<PaymentPromiseReceivable> Receivables { get; set; } = new List<PaymentPromiseReceivable>();
}

/// <summary>
/// Títulos Específicos Vinculados à Promessa de Pagamento.
/// </summary>
public class PaymentPromiseReceivable : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid PaymentPromiseId { get; set; }
    public Guid ReceivableId { get; set; }

    public decimal AllocatedPromisedAmount { get; set; }

    // Navigation
    public PaymentPromise? Promise { get; set; }
}

/// <summary>
/// Acordo Formal de Renegociação de Dívida com Governança de Alçadas.
/// </summary>
public class DebtRenegotiationAgreement : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CollectionCaseId { get; set; }

    public decimal OriginalPrincipal { get; set; }
    public decimal OriginalInterest { get; set; }
    public decimal OriginalPenalty { get; set; }
    public decimal NegotiatedDiscount { get; set; }
    public decimal NegotiatedTotal { get; set; }

    public decimal DownPaymentAmount { get; set; }
    public int NumberOfInstallments { get; set; }
    public DateOnly FirstDueDate { get; set; }

    public DebtRenegotiationStatus Status { get; set; } = DebtRenegotiationStatus.DRAFT;
    public Guid? ApprovalRequestId { get; set; }

    public string CalculationSnapshotJson { get; set; } = "{}";
    public int Version { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }

    // Navigation
    public CollectionCase? CollectionCase { get; set; }
    public ICollection<DebtRenegotiationOriginalReceivable> OriginalReceivables { get; set; } = new List<DebtRenegotiationOriginalReceivable>();
    public ICollection<DebtRenegotiationInstallment> Installments { get; set; } = new List<DebtRenegotiationInstallment>();
}

/// <summary>
/// Títulos originais renegociados (preservados auditavelmente).
/// </summary>
public class DebtRenegotiationOriginalReceivable : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }
    public Guid OriginalReceivableId { get; set; }

    public decimal OriginalAmount { get; set; }

    // Navigation
    public DebtRenegotiationAgreement? Agreement { get; set; }
}

/// <summary>
/// Novas parcelas geradas pelo acordo de renegociação.
/// </summary>
public class DebtRenegotiationInstallment : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid AgreementId { get; set; }

    public int InstallmentNumber { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public Guid? CreatedReceivableId { get; set; }

    // Navigation
    public DebtRenegotiationAgreement? Agreement { get; set; }
}
