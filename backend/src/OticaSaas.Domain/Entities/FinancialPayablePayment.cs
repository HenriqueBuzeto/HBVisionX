using System;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public class FinancialPayablePayment : AuditableEntity
{
    public Guid BranchId { get; private set; }
    public Guid FinancialPayableId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal InterestAmount { get; private set; }
    public decimal PenaltyAmount { get; private set; }
    public DateTimeOffset PaidAt { get; private set; }
    public string PaymentMethod { get; private set; } = string.Empty;
    public Guid? CashAccountId { get; private set; }
    public Guid UserId { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? Notes { get; private set; }
    public string? ExternalReference { get; private set; }

    public FinancialPayable? FinancialPayable { get; private set; }

    protected FinancialPayablePayment() { }

    public FinancialPayablePayment(
        Guid tenantId,
        Guid branchId,
        Guid financialPayableId,
        decimal amount,
        decimal discountAmount,
        decimal interestAmount,
        decimal penaltyAmount,
        DateTimeOffset paidAt,
        string paymentMethod,
        Guid userId,
        Guid? cashAccountId = null,
        string? idempotencyKey = null,
        string? notes = null,
        string? externalReference = null)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be greater than zero");

        TenantId = tenantId;
        BranchId = branchId;
        FinancialPayableId = financialPayableId;
        Amount = amount;
        DiscountAmount = discountAmount >= 0 ? discountAmount : 0;
        InterestAmount = interestAmount >= 0 ? interestAmount : 0;
        PenaltyAmount = penaltyAmount >= 0 ? penaltyAmount : 0;
        PaidAt = paidAt;
        PaymentMethod = paymentMethod ?? string.Empty;
        CashAccountId = cashAccountId;
        UserId = userId;
        IdempotencyKey = idempotencyKey;
        Notes = notes;
        ExternalReference = externalReference;
    }
}
