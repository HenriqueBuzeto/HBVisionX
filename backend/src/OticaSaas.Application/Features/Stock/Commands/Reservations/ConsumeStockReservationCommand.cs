using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class ConsumeStockReservationCommand : IRequest<StockMovementResultDto>
{
    public Guid ReservationId { get; set; }
    public decimal QuantityToConsume { get; set; }
    
    public string ConsumerReferenceType { get; set; } = string.Empty;
    public Guid ConsumerReferenceId { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}
