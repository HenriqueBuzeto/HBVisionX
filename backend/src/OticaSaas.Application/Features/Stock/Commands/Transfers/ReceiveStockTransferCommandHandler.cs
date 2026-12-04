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
                .Include(t => t.Discrepancies)
                .SingleOrDefaultAsync(cancellationToken);

            if (transfer == null)
            {
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Transferência não encontrada." };
            }

            if (transfer.Status != StockTransferConstants.StatusDispatched && 
                transfer.Status != StockTransferConstants.StatusInTransit && 
                transfer.Status != StockTransferConstants.StatusPartiallyReceived)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "INVALID_STATUS",
                    ErrorMessage = $"A transferência não está em status que permita recebimento. Status atual: {transfer.Status}."
                };
            }

            bool hadDiscrepancy = false;

            foreach (var reqItem in request.Items)
            {
                var item = transfer.Items.FirstOrDefault(i => i.Id == reqItem.TransferItemId);
                if (item == null) continue;

                var totalClaimedFromTransit = reqItem.ReceivedQuantity + reqItem.DamagedQuantity + reqItem.ShortageQuantity;
                if (totalClaimedFromTransit <= 0 && reqItem.ExcessQuantity <= 0) continue;

                var remainingInTransit = item.DispatchedQuantity - item.ReceivedQuantity - item.DamagedQuantity;

                if (totalClaimedFromTransit > remainingInTransit)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new StockMovementResultDto
                    {
                        Success = false,
                        ErrorCode = "EXCEEDS_DISPATCHED",
                        ErrorMessage = $"A soma de recebido ({reqItem.ReceivedQuantity}), avariado ({reqItem.DamagedQuantity}) e falta ({reqItem.ShortageQuantity}) excede a quantidade em trânsito ({remainingInTransit})."
                    };
                }

                // Buscar valuation do movimento de saída de transferência correspondente
                var outMov = await _dbContext.StockMovements
                    .Where(m => m.TenantId == request.TenantId 
                             && m.ReferenceType == "TRANSFER" 
                             && m.ReferenceId == transfer.Id 
                             && m.ProductId == item.ProductId
                             && m.MovementType == StockMovementTypes.TransferOut)
                    .OrderByDescending(m => m.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                var unitCost = item.UnitCost ?? outMov?.UnitCost;

                // 1. Quantidade Íntegra Recebida (Entra no Físico Disponível do Destino)
                if (reqItem.ReceivedQuantity > 0)
                {
                    item.ReceivedQuantity += reqItem.ReceivedQuantity;

                    var postingId = $"AUTO:TRANSFER_IN:{transfer.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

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
                        UnitCost = unitCost,
                        ValuationSource = unitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.TransferIn,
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
                }

                // 2. Quantidade Avariada (Entra em Bloqueio/Quarentena no Destino)
                if (reqItem.DamagedQuantity > 0)
                {
                    item.DamagedQuantity += reqItem.DamagedQuantity;
                    hadDiscrepancy = true;

                    var postingId = $"AUTO:TRANSFER_DAMAGED:{transfer.Id}:{item.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

                    var movementRequest = new StockMovementRequestDto
                    {
                        TenantId = request.TenantId,
                        BranchId = transfer.DestinationBranchId,
                        WarehouseId = transfer.DestinationWarehouseId,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        PhysicalDelta = reqItem.DamagedQuantity,
                        ReservedDelta = 0,
                        BlockedDelta = reqItem.DamagedQuantity, // Bloqueado imediatamente para não vender
                        QuarantineDelta = 0,
                        UnitCost = unitCost,
                        ValuationSource = unitCost != null ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE",
                        MovementType = StockMovementTypes.TransferIn,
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

                    // Registra Divergência de Avaria
                    _dbContext.StockTransferDiscrepancies.Add(new StockTransferDiscrepancy
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        StockTransferId = transfer.Id,
                        StockTransferItemId = item.Id,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        ExpectedQuantity = remainingInTransit,
                        ReceivedQuantity = reqItem.ReceivedQuantity,
                        DiscrepancyQuantity = reqItem.DamagedQuantity,
                        DiscrepancyType = StockTransferConstants.DiscrepancyDamaged,
                        Reason = "Item avariado no transporte ou conferência.",
                        Notes = reqItem.Notes,
                        Status = "PENDING",
                        ReportedBy = request.UserId,
                        ReportedAt = DateTimeOffset.UtcNow,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    });
                }

                // 3. Falta Física (Mercadoria não encontrada no pacote)
                if (reqItem.ShortageQuantity > 0)
                {
                    hadDiscrepancy = true;
                    _dbContext.StockTransferDiscrepancies.Add(new StockTransferDiscrepancy
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        StockTransferId = transfer.Id,
                        StockTransferItemId = item.Id,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        ExpectedQuantity = remainingInTransit,
                        ReceivedQuantity = reqItem.ReceivedQuantity,
                        DiscrepancyQuantity = reqItem.ShortageQuantity,
                        DiscrepancyType = StockTransferConstants.DiscrepancyShortage,
                        Reason = "Falta física identificada na conferência de recebimento.",
                        Notes = reqItem.Notes,
                        Status = "PENDING",
                        ReportedBy = request.UserId,
                        ReportedAt = DateTimeOffset.UtcNow,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    });
                }

                // 4. Sobra Inesperada (Mercadoria a mais - Não entra automaticamente em estoque disponível)
                if (reqItem.ExcessQuantity > 0)
                {
                    hadDiscrepancy = true;
                    _dbContext.StockTransferDiscrepancies.Add(new StockTransferDiscrepancy
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        StockTransferId = transfer.Id,
                        StockTransferItemId = item.Id,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        ExpectedQuantity = remainingInTransit,
                        ReceivedQuantity = reqItem.ReceivedQuantity + reqItem.ExcessQuantity,
                        DiscrepancyQuantity = reqItem.ExcessQuantity,
                        DiscrepancyType = StockTransferConstants.DiscrepancyExcess,
                        Reason = "Sobra física não documentada recebida no pacote.",
                        Notes = reqItem.Notes,
                        Status = "PENDING",
                        ReportedBy = request.UserId,
                        ReportedAt = DateTimeOffset.UtcNow,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    });
                }

                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            // Verifica se todos os itens foram conferidos (seja por recebimento íntegro, avaria ou falta registrada)
            var trackedDiscrepancies = _dbContext.StockTransferDiscrepancies.Local
                .Where(d => d.StockTransferId == transfer.Id)
                .ToList();

            var persistedDiscrepancies = await _dbContext.StockTransferDiscrepancies
                .Where(d => d.StockTransferId == transfer.Id && !trackedDiscrepancies.Select(td => td.Id).Contains(d.Id))
                .ToListAsync(cancellationToken);

            var allDiscrepancies = trackedDiscrepancies.Concat(persistedDiscrepancies).ToList();

            bool allCompleted = transfer.Items.All(i =>
            {
                var shortages = allDiscrepancies
                    .Where(d => d.StockTransferItemId == i.Id && d.DiscrepancyType == StockTransferConstants.DiscrepancyShortage)
                    .Sum(d => d.DiscrepancyQuantity);

                return (i.ReceivedQuantity + i.DamagedQuantity + shortages) >= i.DispatchedQuantity;
            });

            var totalDiscrepancies = allDiscrepancies.Count;

            if (allCompleted)
            {
                transfer.Status = (hadDiscrepancy || totalDiscrepancies > 0)
                    ? StockTransferConstants.StatusReceiptDiscrepancy 
                    : StockTransferConstants.StatusCompleted;
            }
            else
            {
                transfer.Status = StockTransferConstants.StatusPartiallyReceived;
            }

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
