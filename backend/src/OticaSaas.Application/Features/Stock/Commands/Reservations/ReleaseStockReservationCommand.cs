using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class ReleaseStockReservationCommand : IRequest<StockMovementResultDto>
{
    public Guid ReservationId { get; set; }
    public decimal QuantityToRelease { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}
