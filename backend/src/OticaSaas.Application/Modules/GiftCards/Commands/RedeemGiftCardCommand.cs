using MediatR;
using System;

namespace OticaSaas.Application.Modules.GiftCards.Commands;

public class RedeemGiftCardCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid RedeemingBranchId { get; set; }
    public Guid SaleId { get; set; }
    
    public string Code { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
