using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class ReleaseStockReservationCommandHandler : IRequestHandler<ReleaseStockReservationCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly IStockMovementService _stockMovementService;

    public ReleaseStockReservationCommandHandler(AppDbContext dbContext, IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(ReleaseStockReservationCommand request, CancellationToken cancellationToken)
    {
        if (request.QuantityToRelease <= 0)
        {
            return new StockMovementResultDto { Success = false, ErrorCode = "INVALID_QUANTITY", ErrorMessage = "A quantidade a liberar deve ser maior que zero." };
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            // 1. Obter a Reserva
            // Use FOR UPDATE to lock the reservation row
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

            var remainingToRelease = reservation.Quantity - reservation.ConsumedQuantity - reservation.ReleasedQuantity;

            if (request.QuantityToRelease > remainingToRelease)
            {
                return new StockMovementResultDto 
                { 
                    Success = false, 
                    ErrorCode = "EXCEEDS_REMAINING", 
                    ErrorMessage = $"A quantidade a liberar ({request.QuantityToRelease}) excede o saldo não consumido/não liberado da reserva ({remainingToRelease})." 
                };
            }

            // 2. Registrar a redução de reserva no Ledger
            var postingId = $"AUTO:RESERVATION_RELEASE:{reservation.Id}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            var movementRequest = new StockMovementRequestDto
            {
                TenantId = request.TenantId,
                BranchId = reservation.BranchId,
                WarehouseId = reservation.WarehouseId,
                ProductId = reservation.ProductId,
                ProductVariantId = reservation.ProductVariantId,
                PhysicalDelta = 0,
                ReservedDelta = -request.QuantityToRelease,
                BlockedDelta = 0,
                QuarantineDelta = 0,
                MovementType = "RESERVATION_RELEASE",
                ReferenceType = "RESERVATION",
                ReferenceId = reservation.Id,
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
            reservation.ReleasedQuantity += request.QuantityToRelease;
            reservation.ReleasedBy = request.UserId;
            reservation.ReleasedAt = DateTimeOffset.UtcNow;

            var totalUsed = reservation.ConsumedQuantity + reservation.ReleasedQuantity;
            
            if (totalUsed >= reservation.Quantity)
            {
                reservation.Status = "RELEASED";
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
