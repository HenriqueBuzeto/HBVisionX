using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Queries.Inventory;

public class GetInventoryExecutionQuery : IRequest<InventoryExecutionDto>
{
    public Guid InventoryId { get; set; }
    public Guid TenantId { get; set; }
}
