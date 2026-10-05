using System;

namespace OticaSaas.Domain.Entities;

public class GiftCardTransaction : AuditableEntity
{
    public Guid GiftCardId { get; set; }
    public Guid? BranchId { get; set; }
    
    public string TransactionType { get; set; } = string.Empty; // ISSUE, REDEEM, REVERSAL, CANCEL, EXPIRATION
    public decimal Amount { get; set; } // Positive for ISSUE/REVERSAL, Negative for REDEEM/CANCEL
    
    public decimal BalanceAfter { get; set; }
    
    public Guid? SaleId { get; set; }
    public string? Reason { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
    
    public GiftCard? GiftCard { get; set; }
}
