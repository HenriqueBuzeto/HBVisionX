using System;

namespace OticaSaas.Domain.Entities;

public sealed class AcquirerReconciliationLink : AuditableEntity
{
    public Guid GroupId { get; set; }
    public Guid AcquirerStatementItemId { get; set; }
    public Guid CardSettlementExpectedId { get; set; }
    public Guid? CashMovementId { get; set; }

    public decimal ReconciledAmount { get; set; }
    public decimal MdrDiscrepancy { get; set; }
    public int ConfidenceScore { get; set; }
    public string MatchReason { get; set; } = string.Empty;

    public AcquirerReconciliationGroup? Group { get; set; }
    public AcquirerStatementItem? AcquirerStatementItem { get; set; }
    public CardSettlementExpected? CardSettlementExpected { get; set; }
    public CashMovement? CashMovement { get; set; }
}
