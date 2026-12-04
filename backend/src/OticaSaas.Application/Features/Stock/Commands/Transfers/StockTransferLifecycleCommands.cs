using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class ApproveStockTransferCommand : IRequest<StockMovementResultDto>
{
    public Guid TransferId { get; set; }
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string? Notes { get; set; }
    public string? CorrelationId { get; set; }
}

public class CancelStockTransferCommand : IRequest<StockMovementResultDto>
{
    public Guid TransferId { get; set; }
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}

public class ResolveTransferDiscrepancyCommand : IRequest<StockMovementResultDto>
{
    public Guid TransferId { get; set; }
    public Guid DiscrepancyId { get; set; }
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    /// <summary>
    /// WRITE_OFF (Baixa como perda/avaria), ACCEPT_SHORTAGE (Aceitar falta e ajustar pedido), REVERT_EXCESS
    /// </summary>
    public string Action { get; set; } = string.Empty;
    public string ResolutionNotes { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}
