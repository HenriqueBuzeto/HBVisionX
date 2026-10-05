using System;

namespace OticaSaas.Domain.Entities;

public class FinancialReceivablePaymentReversal : AuditableEntity
{
    public Guid BranchId { get; private set; }
    public Guid FinancialReceivablePaymentId { get; private set; }
    public Guid FinancialReceivableId { get; private set; }
    public decimal RevertedAmount { get; private set; }
    public DateTimeOffset RevertedAt { get; private set; }
    public Guid UserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    public FinancialReceivablePayment? Payment { get; private set; }
    public FinancialReceivable? FinancialReceivable { get; private set; }

    protected FinancialReceivablePaymentReversal() { }

    public FinancialReceivablePaymentReversal(
        Guid tenantId,
        Guid branchId,
        Guid financialReceivableId,
        Guid financialReceivablePaymentId,
        decimal revertedAmount,
        DateTimeOffset revertedAt,
        Guid userId,
        string reason)
    {
        if (revertedAmount <= 0) throw new ArgumentException("RevertedAmount must be greater than zero");
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required for reversal");

        TenantId = tenantId;
        BranchId = branchId;
        FinancialReceivableId = financialReceivableId;
        FinancialReceivablePaymentId = financialReceivablePaymentId;
        RevertedAmount = revertedAmount;
        RevertedAt = revertedAt;
        UserId = userId;
        Reason = reason;
    }
}
