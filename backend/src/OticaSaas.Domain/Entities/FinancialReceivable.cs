using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Domain.Entities;

public sealed class FinancialReceivable : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? SalePaymentId { get; set; }
    public string? OriginType { get; set; }
    public Guid? OriginId { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal OriginalAmount { get; set; }
    public decimal PaidAmount { get; set; }

    public decimal? DiscountAmount { get; set; }
    public decimal? InterestAmount { get; set; }
    public decimal? PenaltyAmount { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? PaidDate { get; set; }

    public string Status { get; set; } = "OPEN"; // OPEN, PARTIALLY_PAID, PAID, CANCELED
    public string Source { get; set; } = "manual";
    public int Version { get; set; } = 1;
    public string? PaymentMethod { get; set; }
    
    public string ReceivableNumber { get; set; } = string.Empty;
    public int? InstallmentNumber { get; set; }
    public int? TotalInstallments { get; set; }

    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
    public Sale? Sale { get; set; }

    public ICollection<FinancialReceivablePayment> Payments { get; set; } = new List<FinancialReceivablePayment>();
    public ICollection<FinancialReceivablePaymentReversal> Reversals { get; set; } = new List<FinancialReceivablePaymentReversal>();

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal TotalDiscounts => Payments.Sum(p => p.DiscountAmount);

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal TotalInterests => Payments.Sum(p => p.InterestAmount);

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal TotalPenalties => Payments.Sum(p => p.PenaltyAmount);

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal TotalReverted => Reversals.Sum(r => r.RevertedAmount);

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal NetPaidAmount => Payments.Any() ? Math.Max(0, Payments.Sum(p => p.Amount) - TotalReverted) : PaidAmount;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal EffectiveAmount => (OriginalAmount > 0 ? OriginalAmount : Amount) + TotalInterests + TotalPenalties - TotalDiscounts;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal RemainingAmount { get => Math.Max(0, EffectiveAmount - NetPaidAmount); set { } }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsOverdue => Status != "PAID" && Status != "CANCELED" && DueDate < DateOnly.FromDateTime(DateTime.UtcNow) && RemainingAmount > 0;

    public void RegisterPayment(FinancialReceivablePayment payment)
    {
        if (payment == null) throw new ArgumentNullException(nameof(payment));
        if (Status == "CANCELED") throw new InvalidOperationException("Cannot register payment on canceled receivable");
        
        // Effective remaining amount before this payment includes the interest and penalties introduced
        var projectedRemaining = RemainingAmount + payment.InterestAmount + payment.PenaltyAmount - payment.DiscountAmount;
        if (payment.Amount > projectedRemaining + 0.0001m)
        {
            throw new InvalidOperationException($"Payment amount exceeds remaining amount ({RemainingAmount:C})");
        }

        Payments.Add(payment);
        RecalculateStatus(payment.PaidAt);
    }

    public void RegisterReversal(FinancialReceivablePaymentReversal reversal)
    {
        if (reversal == null) throw new ArgumentNullException(nameof(reversal));
        var payment = Payments.FirstOrDefault(p => p.Id == reversal.FinancialReceivablePaymentId)
            ?? throw new ArgumentException("Payment transaction not found for reversal");

        Reversals.Add(reversal);
        RecalculateStatus(reversal.RevertedAt);
    }

    private void RecalculateStatus(DateTimeOffset atTime)
    {
        PaidAmount = NetPaidAmount;
        DiscountAmount = TotalDiscounts;
        InterestAmount = TotalInterests;
        PenaltyAmount = TotalPenalties;

        if (RemainingAmount <= 0)
        {
            Status = "PAID";
            PaidDate = DateOnly.FromDateTime(atTime.UtcDateTime);
        }
        else if (PaidAmount > 0)
        {
            Status = "PARTIALLY_PAID";
            PaidDate = null;
        }
        else
        {
            Status = "OPEN";
            PaidDate = null;
        }

        Version++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
