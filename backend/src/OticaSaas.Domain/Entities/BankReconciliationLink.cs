using System;

namespace OticaSaas.Domain.Entities;

public sealed class BankReconciliationLink : AuditableEntity
{
    public Guid GroupId { get; set; }
    public Guid StatementItemId { get; set; }
    public Guid? CashMovementId { get; set; }

    public decimal Amount { get; set; }
    public int ConfidenceScore { get; set; } // 0 a 100
    public string MatchReason { get; set; } = string.Empty; // Explicabilidade do Matching

    public BankReconciliationGroup? Group { get; set; }
    public BankStatementItem? StatementItem { get; set; }
    public CashMovement? CashMovement { get; set; }
}
