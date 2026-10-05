using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class ReceiveStockTransferCommandHandler : IRequestHandler<ReceiveStockTransferCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly IStockMovementService _stockMovementService;

    public ReceiveStockTransferCommandHandler(AppDbContext dbContext, IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(ReceiveStockTransferCommand request, CancellationToken cancellationToken)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            var transferSql = $@"
                SELECT * 
                FROM stock_transfers 
                WHERE id = '{request.TransferId}' AND tenant_id = '{request.TenantId}'
                FOR UPDATE";

            var transfer = await _dbContext.StockTransfers
                .FromSqlRaw(transferSql)
                .Include(t => t.Items)
                .SingleOrDefaultAsync(cancellationToken);

            if (transfer == null)
            {
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Transferência não encontrada." };
            }

            if (transfer.Status != "DISPATCHED" && transfer.Status != "PARTIALLY_RECEIVED")
            {
                return new StockMovementResultDto { Success = false, ErrorCode = "INVALID_STATUS", ErrorMessage = "A transferência não está em status que permita recebimento." };
            }

            bool allFullyReceived = true;

            foreach (var reqItem in request.Items)
            {
                var item = transfer.Items.FirstOrDefault(i => i.Id == reqItem.TransferItemId);
                if (item == null) continue;

                if (reqItem.ReceivedQuantity <= 0) continue;

                var remainingInTransit = item.DispatchedQuantity - item.ReceivedQuantity;

                if (reqItem.ReceivedQuantity > remainingInTransit)
                {
                    return new StockMovementResultDto { Success = false, ErrorCode = "EXCEEDS_DISPATCHED", ErrorMessage = "Não é possível receber mais do que foi despachado/em trânsito." };
                }

                item.ReceivedQuantity += reqItem.ReceivedQuantity;

                var postingId = $"AUTO:TRANSFER_IN:{transfer.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                // Buscar valuation do movimento de saída de transferência correspondente
                var outMov = await _dbContext.StockMovements
                    .Where(m => m.TenantId == request.TenantId 
                             && m.ReferenceType == "TRANSFER" 
                             && m.ReferenceId == transfer.Id 
                             && m.ProductId == item.ProductId
                             && m.MovementType == "TRANSFER_OUT")
                    .OrderByDescending(m => m.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                var movementRequest = new StockMovementRequestDto
                {
                    TenantId = request.TenantId,
                    BranchId = transfer.DestinationBranchId,
                    WarehouseId = transfer.DestinationWarehouseId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    PhysicalDelta = reqItem.ReceivedQuantity,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    QuarantineDelta = 0,
                    UnitCost = outMov?.UnitCost,
                    ValuationSource = outMov?.UnitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                    MovementType = "TRANSFER_IN",
                    ReferenceType = "TRANSFER",
                    ReferenceId = transfer.Id,
                    SourceModule = "inventory",
                    UserId = request.UserId,
                    CorrelationId = request.CorrelationId,
                    PostingId = postingId
                };

                var movementResult = await _stockMovementService.RecordMovementAsync(movementRequest, cancellationToken);

                if (!movementResult.Success)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return movementResult;
                }

                if (item.ReceivedQuantity < item.DispatchedQuantity)
                {
                    allFullyReceived = false;
                }
            }

            // Check if there are other items not fully received
            foreach (var item in transfer.Items)
            {
                if (item.ReceivedQuantity < item.DispatchedQuantity)
                {
                    allFullyReceived = false;
                }
            }

            transfer.Status = allFullyReceived ? "RECEIVED" : "PARTIALLY_RECEIVED";
            transfer.ReceivedBy = request.UserId;
            transfer.ReceivedAt = DateTimeOffset.UtcNow;
            transfer.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new StockMovementResultDto { Success = true, MovementId = transfer.Id };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
