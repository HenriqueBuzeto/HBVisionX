using MediatR;
using System;

namespace OticaSaas.Application.Modules.GiftCards.Commands;

public class ReverseGiftCardCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
