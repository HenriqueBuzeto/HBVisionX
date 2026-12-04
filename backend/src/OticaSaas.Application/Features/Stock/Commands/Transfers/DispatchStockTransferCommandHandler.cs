using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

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

            if (transfer.Status != StockTransferConstants.StatusRequested && 
                transfer.Status != StockTransferConstants.StatusApproved)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"A transferência no status '{transfer.Status}' não pode ser despachada. Esperado: REQUESTED ou APPROVED."
                };
            }

            // Validação de Pré-requisito Fiscal:
            // Se a operação exige NF-e (ex: transferência entre filiais do mesmo titular), não pode ser despachada se rejeitada.
            if (transfer.FiscalStatus == StockTransferConstants.FiscalStatusRejected)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "FISCAL_DOCUMENT_REJECTED",
                    ErrorMessage = "A expedição está bloqueada porque o documento fiscal foi rejeitado pela SEFAZ. Regularize a pendência fiscal."
                };
            }

            foreach (var item in transfer.Items)
            {
                item.DispatchedQuantity = item.RequestedQuantity;
                item.UpdatedAt = DateTimeOffset.UtcNow;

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
                    MovementType = StockMovementTypes.TransferOut,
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
                    return movementResult; // Retorna erro de saldo insuficiente
                }

                // Capturar o custo registrado para rastreabilidade
                if (movementResult.MovementId.HasValue)
                {
                    var mov = await _dbContext.StockMovements
                        .AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Id == movementResult.MovementId.Value, cancellationToken);
                    if (mov != null)
                    {
                        item.UnitCost = mov.UnitCost;
                    }
                }
            }

            transfer.Status = StockTransferConstants.StatusDispatched;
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
