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

    /// <summary>
    /// Lastro financeiro da emissão: "PAID_SALE", "RETURN_CREDIT", "PROMOTIONAL", "MANUAL_BACKED"
    /// </summary>
    public string OriginType { get; set; } = "PAID_SALE";
    public Guid? OriginReferenceId { get; set; }
    public string? Justification { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
