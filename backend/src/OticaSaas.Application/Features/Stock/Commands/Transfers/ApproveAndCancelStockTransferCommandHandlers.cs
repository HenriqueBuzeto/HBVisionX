using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class ApproveStockTransferCommandHandler : IRequestHandler<ApproveStockTransferCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;

    public ApproveStockTransferCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockMovementResultDto> Handle(ApproveStockTransferCommand request, CancellationToken cancellationToken)
    {
        var transfer = await _dbContext.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == request.TransferId && t.TenantId == request.TenantId, cancellationToken);

        if (transfer == null)
        {
            return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Transferência não encontrada." };
        }

        if (transfer.Status != StockTransferConstants.StatusRequested)
        {
            return new StockMovementResultDto
            {
                Success = false,
                ErrorCode = "INVALID_STATUS",
                ErrorMessage = $"Transferência no status '{transfer.Status}' não pode ser aprovada. Esperado: REQUESTED."
            };
        }

        // Aprovação de quantidades solicitadas
        foreach (var item in transfer.Items)
        {
            item.ApprovedQuantity = item.RequestedQuantity;
            item.UpdatedAt = DateTimeOffset.UtcNow;
        }

        transfer.Status = StockTransferConstants.StatusApproved;
        transfer.ApprovedBy = request.UserId;
        transfer.ApprovedAt = DateTimeOffset.UtcNow;
        transfer.UpdatedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            transfer.Notes = string.IsNullOrWhiteSpace(transfer.Notes) ? request.Notes : $"{transfer.Notes} | {request.Notes}";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new StockMovementResultDto { Success = true, MovementId = transfer.Id };
    }
}

public class CancelStockTransferCommandHandler : IRequestHandler<CancelStockTransferCommand, StockMovementResultDto>
{
    private readonly AppDbContext _dbContext;

    public CancelStockTransferCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockMovementResultDto> Handle(CancelStockTransferCommand request, CancellationToken cancellationToken)
    {
        var transfer = await _dbContext.StockTransfers
            .FirstOrDefaultAsync(t => t.Id == request.TransferId && t.TenantId == request.TenantId, cancellationToken);

        if (transfer == null)
        {
            return new StockMovementResultDto { Success = false, ErrorCode = "NOT_FOUND", ErrorMessage = "Transferência não encontrada." };
        }

        // Cancelamento só é permitido ANTES da expedição física (DRAFT, REQUESTED, APPROVED)
        if (transfer.Status == StockTransferConstants.StatusDispatched ||
            transfer.Status == StockTransferConstants.StatusInTransit ||
            transfer.Status == StockTransferConstants.StatusCompleted ||
            transfer.Status == StockTransferConstants.StatusPartiallyReceived)
        {
            return new StockMovementResultDto
            {
                Success = false,
                ErrorCode = "CANNOT_CANCEL_DISPATCHED",
                ErrorMessage = "Não é permitido cancelar uma transferência que já foi despachada ou recebida. Utilize fluxo de devolução ou estorno fiscal."
            };
        }

        transfer.Status = StockTransferConstants.StatusCancelled;
        transfer.Reason = string.IsNullOrWhiteSpace(transfer.Reason) ? request.Reason : $"{transfer.Reason} | Cancelado: {request.Reason}";
        transfer.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new StockMovementResultDto { Success = true, MovementId = transfer.Id };
    }
}
