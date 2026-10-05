using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class RequestStockTransferCommandHandler : IRequestHandler<RequestStockTransferCommand, Guid>
{
    private readonly AppDbContext _dbContext;

    public RequestStockTransferCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> Handle(RequestStockTransferCommand request, CancellationToken cancellationToken)
    {
        if (request.OriginBranchId == request.DestinationBranchId && request.OriginWarehouseId == request.DestinationWarehouseId)
        {
            throw new InvalidOperationException("A origem e o destino da transferência não podem ser exatamente os mesmos.");
        }

        if (request.Items == null || !request.Items.Any())
        {
            throw new InvalidOperationException("A transferência deve conter pelo menos um item.");
        }

        var transferId = Guid.NewGuid();
        var transferNumber = $"TR-{DateTimeOffset.UtcNow.Year}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}";

        var transfer = new StockTransfer
        {
            Id = transferId,
            TenantId = request.TenantId,
            TransferNumber = transferNumber,
            OriginBranchId = request.OriginBranchId,
            OriginWarehouseId = request.OriginWarehouseId,
            DestinationBranchId = request.DestinationBranchId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            Status = "REQUESTED",
            RequestedBy = request.UserId,
            RequestedAt = DateTimeOffset.UtcNow,
            Reason = request.Reason,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        foreach (var item in request.Items)
        {
            if (item.RequestedQuantity <= 0)
            {
                throw new InvalidOperationException("A quantidade requisitada deve ser maior que zero.");
            }

            transfer.Items.Add(new StockTransferItem
            {
                Id = Guid.NewGuid(),
                StockTransferId = transferId,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                RequestedQuantity = item.RequestedQuantity,
                ApprovedQuantity = 0,
                DispatchedQuantity = 0,
                ReceivedQuantity = 0,
                RejectedQuantity = 0
            });
        }

        _dbContext.StockTransfers.Add(transfer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return transferId;
    }
}
