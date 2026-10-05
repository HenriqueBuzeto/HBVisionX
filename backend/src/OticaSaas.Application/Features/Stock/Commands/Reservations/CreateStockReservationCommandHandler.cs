using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Application.Features.Stock.Commands.Reservations;

public class CreateStockReservationCommandHandler : IRequestHandler<CreateStockReservationCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;
    private readonly IStockMovementService _stockMovementService;

    public CreateStockReservationCommandHandler(AppDbContext dbContext, IStockMovementService stockMovementService)
    {
        _dbContext = dbContext;
        _stockMovementService = stockMovementService;
    }

    public async Task<StockMovementResultDto> Handle(CreateStockReservationCommand request, CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0)
        {
            return new StockMovementResultDto { Success = false, ErrorCode = "INVALID_QUANTITY", ErrorMessage = "A quantidade da reserva deve ser maior que zero." };
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        
        try
        {
            var reservationId = Guid.NewGuid();
            var postingId = $"AUTO:RESERVATION_CREATE:{reservationId}";

            // 1. Registrar o aumento de reserva no Ledger
            var movementRequest = new StockMovementRequestDto
            {
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                PhysicalDelta = 0,
                ReservedDelta = request.Quantity,
                BlockedDelta = 0,
                QuarantineDelta = 0,
                MovementType = "RESERVATION_CREATE",
                ReferenceType = request.ReferenceType,
                ReferenceId = request.ReferenceId,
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

            // 2. Criar a entidade StockReservation
            var reservation = new StockReservation
            {
                Id = reservationId,
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                Quantity = request.Quantity,
                ConsumedQuantity = 0,
                ReleasedQuantity = 0,
                Status = "ACTIVE",
                ReferenceType = request.ReferenceType,
                ReferenceId = request.ReferenceId,
                CustomerId = request.CustomerId,
                ExpiresAt = request.ExpiresAt,
                CreatedBy = request.UserId,
                CreatedAt = DateTimeOffset.UtcNow,
                CorrelationId = request.CorrelationId
            };

            _dbContext.StockReservations.Add(reservation);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            movementResult.MovementId = reservation.Id; // Reutilizando a prop pra devolver o ID da reserva
            return movementResult;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
