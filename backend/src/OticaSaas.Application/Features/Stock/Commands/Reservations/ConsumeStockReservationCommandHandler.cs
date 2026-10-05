using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class ConsumeStockReservationCommandHandler : IRequestHandler<ConsumeStockReservationCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly IStockMovementService _stockMovementService;

    public ConsumeStockReservationCommandHandler(AppDbContext dbContext, IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(ConsumeStockReservationCommand request, CancellationToken cancellationToken)
    {
        if (request.QuantityToConsume <= 0)
        {
            return new StockMovementResultDto { Success = false, ErrorCode = "INVALID_QUANTITY", ErrorMessage = "A quantidade a consumir deve ser maior que zero." };
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            // 1. Obter a Reserva com FOR UPDATE
            var reservationSql = $@"
                SELECT * 
                FROM stock_reservations 
                WHERE id = '{request.ReservationId}' AND tenant_id = '{request.TenantId}'
                FOR UPDATE";

            var reservation = await _dbContext.StockReservations
                .FromSqlRaw(reservationSql)
                .SingleOrDefaultAsync(cancellationToken);

            if (reservation == null)
            {
                return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Reserva não encontrada." };
            }

            var remainingToConsume = reservation.Quantity - reservation.ConsumedQuantity - reservation.ReleasedQuantity;

            if (request.QuantityToConsume > remainingToConsume)
            {
                return new StockMovementResultDto 
                { 
                    Success = false, 
                    ErrorCode = "EXCEEDS_REMAINING", 
                    ErrorMessage = $"A quantidade a consumir ({request.QuantityToConsume}) excede o saldo não consumido/não liberado da reserva ({remainingToConsume})." 
                };
            }

            // 2. Registrar o consumo de reserva no Ledger (PhysicalDelta = -Q, ReservedDelta = -Q)
            var postingId = $"AUTO:RESERVATION_CONSUME:{reservation.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            var movementRequest = new StockMovementRequestDto
            {
                TenantId = request.TenantId,
                BranchId = reservation.BranchId,
                WarehouseId = reservation.WarehouseId,
                ProductId = reservation.ProductId,
                ProductVariantId = reservation.ProductVariantId,
                PhysicalDelta = -request.QuantityToConsume, // Estoque físico sai
                ReservedDelta = -request.QuantityToConsume, // Reserva sai
                BlockedDelta = 0,
                QuarantineDelta = 0,
                MovementType = "RESERVATION_CONSUME",
                ReferenceType = request.ConsumerReferenceType, // ex: SALE
                ReferenceId = request.ConsumerReferenceId,     // ex: SaleId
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

            // 3. Atualizar a entidade StockReservation
            reservation.ConsumedQuantity += request.QuantityToConsume;
            
            var totalUsed = reservation.ConsumedQuantity + reservation.ReleasedQuantity;
            
            if (totalUsed >= reservation.Quantity)
            {
                reservation.Status = "CONSUMED";
            }
            else
            {
                reservation.Status = "PARTIALLY_CONSUMED";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return movementResult;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
