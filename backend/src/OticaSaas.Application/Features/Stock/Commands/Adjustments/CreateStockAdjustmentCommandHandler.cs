using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Adjustments;

public class CreateStockAdjustmentCommandHandler : IRequestHandler<CreateStockAdjustmentCommand, StockMovementResultDto>
{
    private readonly IStockMovementService _stockMovementService;

    public CreateStockAdjustmentCommandHandler(IStockMovementService stockMovementService)
    {
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(CreateStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        // Validações básicas de domínio
        if (string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            return new StockMovementResultDto 
            { 
                Success = false, 
                ErrorCode = "REASON_REQUIRED", 
                ErrorMessage = "O motivo (ReasonCode) é obrigatório para ajustes de estoque." 
            };
        }

        if (request.ReasonCode == "OTHER" && string.IsNullOrWhiteSpace(request.Notes))
        {
            return new StockMovementResultDto 
            { 
                Success = false, 
                ErrorCode = "NOTES_REQUIRED", 
                ErrorMessage = "Observações são obrigatórias quando o motivo for OTHER." 
            };
        }

        // Construir request para o serviço
        var adjustmentRequest = new StockAdjustmentRequestDto
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            ProductId = request.ProductId,
            ProductVariantId = request.ProductVariantId,
            TargetPhysicalQuantity = request.TargetPhysicalQuantity,
            ReasonCode = request.ReasonCode,
            Notes = request.Notes,
            UserId = request.UserId,
            CorrelationId = request.CorrelationId,
            PostingId = $"AUTO:MANUAL:ADJUSTMENT:{request.ProductId}:{(request.ProductVariantId.HasValue ? request.ProductVariantId.ToString() : "NOVAR")}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}"
        };

        // Chamar serviço atômico de ajuste
        return await _stockMovementService.AdjustPhysicalQuantityAsync(adjustmentRequest, cancellationToken);
    }
}
