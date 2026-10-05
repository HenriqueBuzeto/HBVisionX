using System;

namespace OticaSaas.Domain.Entities;

public class FinancialPayablePaymentReversal : AuditableEntity
{
    public Guid BranchId { get; private set; }
    public Guid FinancialPayableId { get; private set; }
    public Guid FinancialPayablePaymentId { get; private set; }
    public decimal RevertedAmount { get; private set; }
    public DateTimeOffset RevertedAt { get; private set; }
    public Guid UserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    public FinancialPayable? FinancialPayable { get; private set; }
    public FinancialPayablePayment? FinancialPayablePayment { get; private set; }

    protected FinancialPayablePaymentReversal() { }

    public FinancialPayablePaymentReversal(
        Guid tenantId,
        Guid branchId,
        Guid financialPayableId,
        Guid financialPayablePaymentId,
        decimal revertedAmount,
        DateTimeOffset revertedAt,
        Guid userId,
        string reason)
    {
        if (revertedAmount <= 0) throw new ArgumentException("RevertedAmount must be greater than zero");
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required for reversal");

        TenantId = tenantId;
        BranchId = branchId;
        FinancialPayableId = financialPayableId;
        FinancialPayablePaymentId = financialPayablePaymentId;
        RevertedAmount = revertedAmount;
        RevertedAt = revertedAt;
        UserId = userId;
        Reason = reason;
    }
}
