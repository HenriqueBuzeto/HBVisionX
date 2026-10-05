using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Inventory;

public class StockMovementService : IStockMovementService
{
    private readonly AppDbContext _dbContext;

    public StockMovementService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockMovementResultDto> RecordMovementAsync(StockMovementRequestDto request, CancellationToken cancellationToken = default)
    {
        var isAmbientTransaction = _dbContext.Database.CurrentTransaction != null;
        var transaction = isAmbientTransaction 
            ? _dbContext.Database.CurrentTransaction 
            : await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            StockBalance? balance = null;
            if (_dbContext.Database.IsRelational())
            {
                var balanceSql = $@"
                    SELECT * 
                    FROM stock_balances 
                    WHERE tenant_id = '{request.TenantId}'
                      AND branch_id = '{request.BranchId}'
                      AND warehouse_id = '{request.WarehouseId}'
                      AND product_id = '{request.ProductId}'
                      AND product_variant_id IS NOT DISTINCT FROM {(request.ProductVariantId.HasValue ? $"'{request.ProductVariantId.Value}'" : "NULL")}
                    FOR UPDATE";
                
                balance = await _dbContext.StockBalances
                    .FromSqlRaw(balanceSql)
                    .SingleOrDefaultAsync(cancellationToken);
            }
            else
            {
                balance = await _dbContext.StockBalances
                    .SingleOrDefaultAsync(b => b.TenantId == request.TenantId 
                                            && b.BranchId == request.BranchId
                                            && b.WarehouseId == request.WarehouseId
                                            && b.ProductId == request.ProductId
                                            && b.ProductVariantId == request.ProductVariantId, cancellationToken);
            }

            bool isNew = false;
            
            if (balance == null)
            {
                isNew = true;
                balance = new StockBalance
                {
                    TenantId = request.TenantId,
                    BranchId = request.BranchId,
                    WarehouseId = request.WarehouseId,
                    ProductId = request.ProductId,
                    ProductVariantId = request.ProductVariantId,
                    PhysicalQuantity = 0,
                    ReservedQuantity = 0,
                    BlockedQuantity = 0,
                    QuarantineQuantity = 0,
                    Status = "active"
                };
                
                // Entity is not attached because we didn't query it. Add it.
                _dbContext.StockBalances.Add(balance);
            }

            var prevPhysical = balance.PhysicalQuantity;
            var prevAverageCost = balance.AverageCost;
            decimal? unitCost = request.UnitCost;
            decimal? valueDelta = null;
            string costStatus = "UNAVAILABLE";
            string? valuationSource = null;
            decimal? newAverageCost = prevAverageCost;

            if (request.PhysicalDelta > 0)
            {
                // ENTRADA DE ESTOQUE
                if (unitCost.HasValue && unitCost.Value >= 0)
                {
                    valueDelta = Math.Round(request.PhysicalDelta * unitCost.Value, 4);
                    costStatus = "FINAL";
                    valuationSource = request.ValuationSource ?? "INVENTORY_WEIGHTED_AVERAGE";

                    if (prevPhysical <= 0 || !prevAverageCost.HasValue)
                    {
                        // Estoque inicial zero ou sem custo prévio válido
                        newAverageCost = Math.Round(unitCost.Value, 4);
                    }
                    else
                    {
                        // Média Ponderada Móvel Canônica:
                        // NewAverageCost = (PreviousPhysical * PreviousAverageCost + IncomingQuantity * IncomingUnitCost) / (PreviousPhysical + IncomingQuantity)
                        var totalPreviousValue = prevPhysical * prevAverageCost.Value;
                        var totalIncomingValue = request.PhysicalDelta * unitCost.Value;
                        var totalQuantity = prevPhysical + request.PhysicalDelta;
                        newAverageCost = Math.Round((totalPreviousValue + totalIncomingValue) / totalQuantity, 4);
                    }

                    balance.AverageCost = newAverageCost;
                    balance.CostStatus = "FINAL";
                    balance.CostUpdatedAt = DateTimeOffset.UtcNow;
                }
                else
                {
                    // Entrada sem valuation conhecido (ex: sem reconciliação/sem custo)
                    costStatus = "UNAVAILABLE";
                    valuationSource = "UNAVAILABLE";
                }
            }
            else if (request.PhysicalDelta < 0)
            {
                // SAÍDA DE ESTOQUE
                var outgoingQty = Math.Abs(request.PhysicalDelta);
                if (prevAverageCost.HasValue)
                {
                    unitCost = prevAverageCost.Value;
                    valueDelta = Math.Round(outgoingQty * unitCost.Value, 4);
                    costStatus = "FINAL";
                    valuationSource = "INVENTORY_WEIGHTED_AVERAGE";
                    // Saída normal NÃO altera AverageCost unitário
                    newAverageCost = prevAverageCost;
                }
                else
                {
                    unitCost = null;
                    valueDelta = null;
                    costStatus = "UNAVAILABLE";
                    valuationSource = "UNAVAILABLE";
                    newAverageCost = null;
                }
            }

            var movement = new StockMovement
            {
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                MovementType = request.MovementType,
                
                PhysicalDelta = request.PhysicalDelta,
                ReservedDelta = request.ReservedDelta,
                BlockedDelta = request.BlockedDelta,
                QuarantineDelta = request.QuarantineDelta,
                
                PhysicalBefore = balance.PhysicalQuantity,
                ReservedBefore = balance.ReservedQuantity,
                BlockedBefore = balance.BlockedQuantity,
                QuarantineBefore = balance.QuarantineQuantity,

                AverageCostBefore = prevAverageCost,
                AverageCostAfter = newAverageCost,
                UnitCost = unitCost,
                ValueDelta = valueDelta,
                CostStatus = costStatus,
                ValuationSource = valuationSource,
                
                ReferenceType = request.ReferenceType,
                ReferenceId = request.ReferenceId,
                SourceModule = request.SourceModule,
                Reason = request.Reason,
                Notes = request.Notes,
                UserId = request.UserId,
                CorrelationId = request.CorrelationId,
                PostingId = request.PostingId ?? $"AUTO:{request.ReferenceType}:{request.ReferenceId}:{request.MovementType}:{request.ProductId}:{(request.ProductVariantId.HasValue ? request.ProductVariantId.ToString() : "NOVAR")}",
                ReversalOfMovementId = request.ReversalOfMovementId,
                
                Status = "posted"
            };

            // Apply deltas
            balance.PhysicalQuantity += request.PhysicalDelta;
            balance.ReservedQuantity += request.ReservedDelta;
            balance.BlockedQuantity += request.BlockedDelta;
            balance.QuarantineQuantity += request.QuarantineDelta;
            
            // Set after snapshots
            movement.PhysicalAfter = balance.PhysicalQuantity;
            movement.ReservedAfter = balance.ReservedQuantity;
            movement.BlockedAfter = balance.BlockedQuantity;
            movement.QuarantineAfter = balance.QuarantineQuantity;

            // Business invariant check
            if (balance.AvailableQuantity < 0)
            {
                return new StockMovementResultDto 
                { 
                    Success = false, 
                    ErrorCode = "INSUFFICIENT_STOCK", 
                    ErrorMessage = $"Estoque insuficiente. Disponível: {balance.AvailableQuantity - request.PhysicalDelta + request.ReservedDelta + request.BlockedDelta + request.QuarantineDelta}, Requisitado: {-request.PhysicalDelta}" 
                };
            }
            if (balance.PhysicalQuantity < 0 || balance.ReservedQuantity < 0 || balance.BlockedQuantity < 0 || balance.QuarantineQuantity < 0)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "NEGATIVE_BUCKET",
                    ErrorMessage = "A operação resultaria em saldo negativo em um dos buckets."
                };
            }

            _dbContext.StockMovements.Add(movement);

            // Execute retry strategy for UPSERT conflicts (first time creation)
            int retryCount = 0;
            while (true)
            {
                try
                {
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    
                    if (!isAmbientTransaction && transaction != null)
                        await transaction.CommitAsync(cancellationToken);
                    
                    return new StockMovementResultDto
                    {
                        Success = true,
                        MovementId = movement.Id,
                        ResultingAvailableQuantity = balance.AvailableQuantity
                    };
                }
                catch (DbUpdateException ex)
                {
                    if (isNew && retryCount == 0 && IsUniqueConstraintViolation(ex))
                    {
                        // Some other thread just inserted the balance. 
                        // Rollback, and we could recursively call this method, or just fail and let the caller retry.
                        // In a real scenario with optimistic/pessimistic, we can retry the whole transaction block.
                        if (!isAmbientTransaction && transaction != null)
                            await transaction.RollbackAsync(cancellationToken);
                        throw new InvalidOperationException("Concurrency exception while creating first balance. Retry requested.");
                    }
                    
                    // If it's an idempotency violation (ux_stock_movements_idempotency)
                    if (IsIdempotencyViolation(ex))
                    {
                         if (!isAmbientTransaction && transaction != null)
                             await transaction.RollbackAsync(cancellationToken);
                         return new StockMovementResultDto 
                         { 
                            Success = true, // We consider it successful if it was already processed
                            ErrorCode = "ALREADY_PROCESSED"
                         };
                    }
                    
                    throw;
                }
            }
        }
        catch (Exception)
        {
            if (!isAmbientTransaction && transaction != null)
                await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (!isAmbientTransaction && transaction != null)
                await transaction.DisposeAsync();
        }
    }
    public async Task<StockMovementResultDto> AdjustPhysicalQuantityAsync(StockAdjustmentRequestDto request, CancellationToken cancellationToken = default)
    {
        var isAmbientTransaction = _dbContext.Database.CurrentTransaction != null;
        var transaction = isAmbientTransaction 
            ? _dbContext.Database.CurrentTransaction 
            : await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            StockBalance? balance = null;
            if (_dbContext.Database.IsRelational())
            {
                var balanceSql = $@"
                    SELECT * 
                    FROM stock_balances 
                    WHERE tenant_id = '{request.TenantId}'
                      AND branch_id = '{request.BranchId}'
                      AND warehouse_id = '{request.WarehouseId}'
                      AND product_id = '{request.ProductId}'
                      AND product_variant_id IS NOT DISTINCT FROM {(request.ProductVariantId.HasValue ? $"'{request.ProductVariantId.Value}'" : "NULL")}
                    FOR UPDATE";
                
                balance = await _dbContext.StockBalances
                    .FromSqlRaw(balanceSql)
                    .SingleOrDefaultAsync(cancellationToken);
            }
            else
            {
                balance = await _dbContext.StockBalances
                    .SingleOrDefaultAsync(b => b.TenantId == request.TenantId 
                                            && b.BranchId == request.BranchId
                                            && b.WarehouseId == request.WarehouseId
                                            && b.ProductId == request.ProductId
                                            && b.ProductVariantId == request.ProductVariantId, cancellationToken);
            }

            bool isNew = false;
            
            if (balance == null)
            {
                isNew = true;
                balance = new StockBalance
                {
                    TenantId = request.TenantId,
                    BranchId = request.BranchId,
                    WarehouseId = request.WarehouseId,
                    ProductId = request.ProductId,
                    ProductVariantId = request.ProductVariantId,
                    PhysicalQuantity = 0,
                    ReservedQuantity = 0,
                    BlockedQuantity = 0,
                    QuarantineQuantity = 0,
                    Status = "active"
                };
                
                _dbContext.StockBalances.Add(balance);
            }

            var physicalBefore = balance.PhysicalQuantity;
            var physicalDelta = request.TargetPhysicalQuantity - physicalBefore;

            if (physicalDelta == 0)
            {
                return new StockMovementResultDto 
                { 
                    Success = true, 
                    ErrorMessage = "NO_CHANGES" 
                };
            }

            decimal? adjUnitCost = null;
            decimal? adjValueDelta = null;
            string adjCostStatus = "UNAVAILABLE";
            string? adjValuationSource = null;

            if (physicalDelta < 0 && balance.AverageCost.HasValue)
            {
                adjUnitCost = balance.AverageCost.Value;
                adjValueDelta = Math.Round(Math.Abs(physicalDelta) * adjUnitCost.Value, 4);
                adjCostStatus = "FINAL";
                adjValuationSource = "INVENTORY_WEIGHTED_AVERAGE";
            }

            var movement = new StockMovement
            {
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                MovementType = physicalDelta >= 0 ? "INVENTORY_ADJUSTMENT_IN" : "INVENTORY_ADJUSTMENT_OUT",
                
                PhysicalDelta = physicalDelta,
                ReservedDelta = 0,
                BlockedDelta = 0,
                QuarantineDelta = 0,
                
                PhysicalBefore = physicalBefore,
                ReservedBefore = balance.ReservedQuantity,
                BlockedBefore = balance.BlockedQuantity,
                QuarantineBefore = balance.QuarantineQuantity,

                AverageCostBefore = balance.AverageCost,
                AverageCostAfter = balance.AverageCost,
                UnitCost = adjUnitCost,
                ValueDelta = adjValueDelta,
                CostStatus = adjCostStatus,
                ValuationSource = adjValuationSource,
                
                ReferenceType = "MANUAL",
                ReferenceId = null,
                SourceModule = "inventory",
                Reason = request.ReasonCode,
                Notes = request.Notes,
                UserId = request.UserId,
                CorrelationId = request.CorrelationId,
                PostingId = request.PostingId ?? $"AUTO:MANUAL:ADJUSTMENT:{request.ProductId}:{(request.ProductVariantId.HasValue ? request.ProductVariantId.ToString() : "NOVAR")}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
                
                Status = "posted"
            };

            // Apply delta
            balance.PhysicalQuantity = request.TargetPhysicalQuantity;
            
            // Set after snapshots
            movement.PhysicalAfter = balance.PhysicalQuantity;
            movement.ReservedAfter = balance.ReservedQuantity;
            movement.BlockedAfter = balance.BlockedQuantity;
            movement.QuarantineAfter = balance.QuarantineQuantity;

            // Business invariant check
            if (balance.AvailableQuantity < 0)
            {
                return new StockMovementResultDto 
                { 
                    Success = false, 
                    ErrorCode = "INSUFFICIENT_STOCK", 
                    ErrorMessage = $"Ajuste bloqueado: A quantidade física ({balance.PhysicalQuantity}) não pode ser menor que a soma de reservas e bloqueios ({balance.ReservedQuantity + balance.BlockedQuantity + balance.QuarantineQuantity})."
                };
            }
            if (balance.PhysicalQuantity < 0)
            {
                return new StockMovementResultDto
                {
                    Success = false,
                    ErrorCode = "NEGATIVE_BUCKET",
                    ErrorMessage = "A operação resultaria em quantidade física negativa."
                };
            }

            _dbContext.StockMovements.Add(movement);

            // Execute retry strategy for UPSERT conflicts
            int retryCount = 0;
            while (true)
            {
                try
                {
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    
                    if (!isAmbientTransaction && transaction != null)
                        await transaction.CommitAsync(cancellationToken);
                    
                    return new StockMovementResultDto
                    {
                        Success = true,
                        MovementId = movement.Id,
                        ResultingAvailableQuantity = balance.AvailableQuantity
                    };
                }
                catch (DbUpdateException ex)
                {
                    if (isNew && retryCount == 0 && IsUniqueConstraintViolation(ex))
                    {
                        if (!isAmbientTransaction && transaction != null)
                            await transaction.RollbackAsync(cancellationToken);
                        throw new InvalidOperationException("Concurrency exception while creating first balance. Retry requested.");
                    }
                    
                    if (IsIdempotencyViolation(ex))
                    {
                         if (!isAmbientTransaction && transaction != null)
                             await transaction.RollbackAsync(cancellationToken);
                         return new StockMovementResultDto 
                         { 
                            Success = true,
                            ErrorCode = "ALREADY_PROCESSED"
                         };
                    }
                    
                    throw;
                }
            }
        }
        catch (Exception)
        {
            if (!isAmbientTransaction && transaction != null)
                await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (!isAmbientTransaction && transaction != null)
                await transaction.DisposeAsync();
        }
    }
    
    private bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        // Simple check for Postgres unique constraint violation
        return ex.InnerException != null && ex.InnerException.Message.Contains("23505"); 
    }
    
    private bool IsIdempotencyViolation(DbUpdateException ex)
    {
        return ex.InnerException != null && (ex.InnerException.Message.Contains("ux_stock_movements_idempotency") || ex.InnerException.Message.Contains("ux_stock_movements_operation_key"));
    }
}
