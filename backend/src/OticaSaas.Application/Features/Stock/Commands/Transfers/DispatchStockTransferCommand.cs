using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class DispatchStockTransferCommand : IRequest<StockMovementResultDto>
{
    public Guid TransferId { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}
