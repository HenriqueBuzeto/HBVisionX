using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Adjustments;

public class CreateStockAdjustmentCommand : IRequest<StockMovementResultDto>
{
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public decimal TargetPhysicalQuantity { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string? Notes { get; set; }
    
    // Auth context (passed from controller)
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string? CorrelationId { get; set; }
}
