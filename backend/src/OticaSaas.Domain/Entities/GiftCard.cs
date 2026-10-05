using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class GiftCard : AuditableEntity
{
    public Guid IssuedBranchId { get; set; }
    
    // Configurable scope: "TENANT", "BRANCH"
    public string RedeemScope { get; set; } = "TENANT"; 
    
    // Secure friendly code for lookups. 
    public string Code { get; set; } = string.Empty;
    public string MaskedCode => Code.Length > 4 ? new string('*', Code.Length - 4) + Code.Substring(Code.Length - 4) : Code;
    
    public decimal OriginalBalance { get; set; }
    public decimal AvailableBalance { get; set; }
    
    public string Status { get; set; } = "ACTIVE"; // ACTIVE, DEPLETED, EXPIRED, CANCELLED
    
    public DateTimeOffset? ValidUntil { get; set; }
    
    public Guid? BuyerCustomerId { get; set; }
    public Guid? BeneficiaryCustomerId { get; set; }
    public string? Message { get; set; }
    
    public long Version { get; set; } = 1;
    
    private readonly List<GiftCardTransaction> _transactions = new();
    public IReadOnlyCollection<GiftCardTransaction> Transactions => _transactions.AsReadOnly();
}
