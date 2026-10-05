using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class CreateStockReservationCommand : IRequest<StockMovementResultDto>
{
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public decimal Quantity { get; set; }
    
    public string ReferenceType { get; set; } = string.Empty;
    public Guid ReferenceId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}
