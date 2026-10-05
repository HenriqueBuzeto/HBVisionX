using System;
using MediatR;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class ApproveInventoryCommand : IRequest<bool>
{
    public Guid InventoryId { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}
