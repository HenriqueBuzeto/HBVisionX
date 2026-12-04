using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class ReceiveStockTransferCommand : IRequest<StockMovementResultDto>
{
    public Guid TransferId { get; set; }
    
    public List<ReceiveTransferItemDto> Items { get; set; } = new();

    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}

public class ReceiveTransferItemDto
{
    public Guid TransferItemId { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public decimal ShortageQuantity { get; set; }
    public decimal ExcessQuantity { get; set; }
    public string? Notes { get; set; }
}
