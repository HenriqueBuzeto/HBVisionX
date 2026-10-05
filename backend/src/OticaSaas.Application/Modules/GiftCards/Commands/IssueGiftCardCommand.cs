using MediatR;
using System;

namespace OticaSaas.Application.Modules.GiftCards.Commands;

public class IssueGiftCardCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid IssuedBranchId { get; set; }
    
    public decimal Amount { get; set; }
    public string RedeemScope { get; set; } = "TENANT"; 
    
    public DateTimeOffset? ValidUntil { get; set; }
    
    public Guid? BuyerCustomerId { get; set; }
    public Guid? BeneficiaryCustomerId { get; set; }
    public string? Message { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
