using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Domain.Entities;

public sealed class FinancialPayable : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? PurchaseId { get; set; }
    public Guid? PurchaseReconciliationId { get; set; }
    public Guid? FinancialAccountId { get; set; }

    public string PayableNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal OriginalAmount { get; set; }
    public decimal Amount { get; set; } // Backward compatibility fallback

    public DateOnly CompetenceDate { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? PaidDate { get; set; }

    public string Status { get; set; } = "OPEN"; // OPEN, PARTIALLY_PAID, PAID, CANCELED
    public string Source { get; set; } = "manual";
    public string OriginType { get; set; } = "Manual"; // Manual, Purchase, PurchaseReconciliation, NFe
    public Guid? OriginId { get; set; }

    public string? DocumentType { get; set; } // NFe, NFSe, Recibo, Fatura, Contrato
    public string? DocumentNumber { get; set; }
    public string? FiscalKey { get; set; } // Chave de acesso NFe de 44 dígitos
    public string? PaymentMethod { get; set; }

    public decimal PaidAmount { get; set; }
    public int InstallmentNumber { get; set; } = 1;
    public int TotalInstallments { get; set; } = 1;
    public int Version { get; set; } = 1;

    public Branch? Branch { get; set; }
    public Supplier? Supplier { get; set; }
    public FinancialAccount? FinancialAccount { get; set; }

    private readonly List<FinancialPayablePayment> _payments = new();
    public IReadOnlyCollection<FinancialPayablePayment> Payments => _payments.AsReadOnly();

    private readonly List<FinancialPayablePaymentReversal> _reversals = new();
    public IReadOnlyCollection<FinancialPayablePaymentReversal> Reversals => _reversals.AsReadOnly();

    public decimal TotalDiscounts => _payments.Sum(p => p.DiscountAmount);
    public decimal TotalInterests => _payments.Sum(p => p.InterestAmount);
    public decimal TotalPenalties => _payments.Sum(p => p.PenaltyAmount);
    public decimal TotalReverted => _reversals.Sum(r => r.RevertedAmount);

    public decimal NetPaidAmount
    {
        get
        {
            if (_payments.Count > 0)
            {
                return _payments.Sum(p => p.Amount) - TotalReverted;
            }
            return PaidAmount;
        }
    }

    public decimal EffectiveAmount => (OriginalAmount > 0 ? OriginalAmount : Amount) + TotalInterests + TotalPenalties - TotalDiscounts;

    public decimal RemainingAmount
    {
        get => Math.Max(0, EffectiveAmount - NetPaidAmount);
        set { } // No-op setter for EF Core backwards compatibility
    }

    public bool IsOverdue => Status != "PAID" && Status != "CANCELED" && DueDate < DateOnly.FromDateTime(DateTime.UtcNow) && RemainingAmount > 0;

    public void RegisterPayment(FinancialPayablePayment payment)
    {
        if (payment == null) throw new ArgumentNullException(nameof(payment));
        if (Status == "CANCELED") throw new InvalidOperationException("Cannot register payment on a canceled payable");

        var currentRemaining = RemainingAmount;
        var effectivePayAmount = payment.Amount + payment.InterestAmount + payment.PenaltyAmount - payment.DiscountAmount;

        if (effectivePayAmount > currentRemaining + 0.0001m)
        {
            throw new InvalidOperationException($"Effective payment amount ({effectivePayAmount:C}) exceeds remaining amount ({currentRemaining:C})");
        }

        _payments.Add(payment);
        PaidAmount = NetPaidAmount;
        PaidDate = DateOnly.FromDateTime(payment.PaidAt.DateTime);
        PaymentMethod = payment.PaymentMethod;
        Version++;
        RecalculateStatus();
    }

    public void RegisterReversal(FinancialPayablePaymentReversal reversal)
    {
        if (reversal == null) throw new ArgumentNullException(nameof(reversal));

        var targetPayment = _payments.FirstOrDefault(p => p.Id == reversal.FinancialPayablePaymentId);
        if (targetPayment == null)
        {
            throw new InvalidOperationException("Target payment not found for reversal");
        }

        var existingRevertedForPayment = _reversals
            .Where(r => r.FinancialPayablePaymentId == reversal.FinancialPayablePaymentId)
            .Sum(r => r.RevertedAmount);

        var maxReversibleForPayment = targetPayment.Amount - existingRevertedForPayment;
        if (reversal.RevertedAmount > maxReversibleForPayment + 0.0001m)
        {
            throw new InvalidOperationException($"Reversal amount ({reversal.RevertedAmount:C}) exceeds maximum reversible amount ({maxReversibleForPayment:C}) for this payment");
        }

        _reversals.Add(reversal);
        PaidAmount = NetPaidAmount;
        Version++;
        RecalculateStatus();
    }

    private void RecalculateStatus()
    {
        var remaining = RemainingAmount;
        if (remaining <= 0.0001m && NetPaidAmount > 0)
        {
            Status = "PAID";
        }
        else if (NetPaidAmount > 0)
        {
            Status = "PARTIALLY_PAID";
            PaidDate = null;
        }
        else
        {
            Status = "OPEN";
            PaidDate = null;
        }
    }
}
