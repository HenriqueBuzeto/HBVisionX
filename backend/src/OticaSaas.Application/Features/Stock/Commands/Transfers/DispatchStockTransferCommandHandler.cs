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

public class DispatchStockTransferCommandHandler : IRequestHandler<DispatchStockTransferCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly IStockMovementService _stockMovementService;

    public DispatchStockTransferCommandHandler(AppDbContext dbContext, IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(DispatchStockTransferCommand request, CancellationToken cancellationToken)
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

            if (transfer.Status != "REQUESTED" && transfer.Status != "APPROVED")
            {
                return new StockMovementResultDto { Success = false, ErrorCode = "INVALID_STATUS", ErrorMessage = "A transferência não pode ser despachada no estado atual." };
            }

            foreach (var item in transfer.Items)
            {
                // Para simplificar o MVP, vamos despachar a mesma quantidade requisitada
                item.DispatchedQuantity = item.RequestedQuantity;

                var postingId = $"AUTO:TRANSFER_OUT:{transfer.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                var movementRequest = new StockMovementRequestDto
                {
                    TenantId = request.TenantId,
                    BranchId = transfer.OriginBranchId,
                    WarehouseId = transfer.OriginWarehouseId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    PhysicalDelta = -item.DispatchedQuantity,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    QuarantineDelta = 0,
                    MovementType = "TRANSFER_OUT",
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
                    return movementResult; // Retorna o erro (ex: INSUFFICIENT_STOCK)
                }
            }

            transfer.Status = "DISPATCHED"; // ou IN_TRANSIT
            transfer.DispatchedBy = request.UserId;
            transfer.DispatchedAt = DateTimeOffset.UtcNow;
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
