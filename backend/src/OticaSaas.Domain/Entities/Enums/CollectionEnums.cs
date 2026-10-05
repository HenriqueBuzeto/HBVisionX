using System;

namespace OticaSaas.Domain.Entities.Enums;

/// <summary>
/// Status operacional do caso de cobrança do cliente.
/// </summary>
public enum CollectionCaseStatus
{
    OPEN = 1,
    IN_CONTACT = 2,
    PROMISE_ACTIVE = 3,
    RENEGOTIATION = 4,
    ESCALATED = 5,
    RESOLVED = 6,
    CLOSED = 7
}

/// <summary>
/// Tipo de ação de cobrança decorrente da régua.
/// </summary>
public enum CollectionActionType
{
    EMAIL = 1,
    SMS = 2,
    WHATSAPP = 3,
    COLLECTOR_TASK = 4,
    CREDIT_REVIEW = 5,
    CREDIT_BLOCK = 6,
    ESCALATE = 7,
    NEGATIVE_LIST_REVIEW = 8
}

/// <summary>
/// Status da execução/entrega da ação de cobrança.
/// </summary>
public enum CollectionActionStatus
{
    PENDING = 1,
    EXECUTED = 2,
    SUPPRESSED_NO_CONTACT = 3,
    SUPPRESSED_BY_PROMISE = 4,
    SUPPRESSED_BY_POLICY = 5,
    FAILED_PROVIDER = 6,
    CANCELLED = 7
}

/// <summary>
/// Status do ciclo de vida da promessa de pagamento.
/// </summary>
public enum PaymentPromiseStatus
{
    PENDING = 1,
    HONORED = 2,
    PARTIALLY_HONORED = 3,
    BROKEN = 4,
    CANCELLED = 5
}

/// <summary>
/// Nível de supressão de ações por promessa de pagamento vigente.
/// </summary>
public enum SuppressionLevel
{
    NONE = 1,
    SOFT_ACTIONS_ONLY = 2,
    AGGRESSIVE_ACTIONS = 3,
    ALL_AUTOMATED_ACTIONS = 4
}

/// <summary>
/// Status do acordo de renegociação de dívida.
/// </summary>
public enum DebtRenegotiationStatus
{
    DRAFT = 1,
    PENDING_APPROVAL = 2,
    APPROVED = 3,
    EXECUTING = 4,
    ACTIVE = 5,
    REJECTED = 6,
    EXECUTION_FAILED = 7,
    CANCELLED = 8
}
