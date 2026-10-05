using System;
using System.Collections.Generic;
using MediatR;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class RequestStockTransferCommand : IRequest<Guid>
{
    public Guid OriginBranchId { get; set; }
    public Guid OriginWarehouseId { get; set; }
    public Guid DestinationBranchId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    
    public List<TransferItemDto> Items { get; set; } = new();

    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}

public class TransferItemDto
{
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public decimal RequestedQuantity { get; set; }
}
