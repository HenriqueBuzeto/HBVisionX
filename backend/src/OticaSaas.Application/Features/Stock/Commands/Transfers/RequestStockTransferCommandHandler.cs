using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Transfers;

public class RequestStockTransferCommandHandler : IRequestHandler<RequestStockTransferCommand, Guid>
{
    private readonly AppDbContext _dbContext;
    private readonly StockOperationClassificationService _classificationService;

    public RequestStockTransferCommandHandler(
        AppDbContext dbContext,
        StockOperationClassificationService classificationService)
    {
        _dbContext = dbContext;
        _classificationService = classificationService;
    }

    public RequestStockTransferCommandHandler(AppDbContext dbContext)
        : this(dbContext, new StockOperationClassificationService())
    {
    }

    public async Task<Guid> Handle(RequestStockTransferCommand request, CancellationToken cancellationToken)
    {
        if (request.Items == null || !request.Items.Any())
        {
            throw new InvalidOperationException("A transferência deve conter pelo menos um item.");
        }

        var originBranch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.OriginBranchId && b.TenantId == request.TenantId, cancellationToken)
            ?? throw new InvalidOperationException("Estabelecimento de origem não encontrado.");

        var destBranch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.DestinationBranchId && b.TenantId == request.TenantId, cancellationToken)
            ?? throw new InvalidOperationException("Estabelecimento de destino não encontrado.");

        var originWarehouse = await _dbContext.Warehouses
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == request.OriginWarehouseId && w.TenantId == request.TenantId, cancellationToken)
            ?? throw new InvalidOperationException("Depósito de origem não encontrado.");

        var destWarehouse = await _dbContext.Warehouses
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == request.DestinationWarehouseId && w.TenantId == request.TenantId, cancellationToken)
            ?? throw new InvalidOperationException("Depósito de destino não encontrado.");

        var originFiscal = await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.BranchId == originBranch.Id && f.TenantId == request.TenantId, cancellationToken);

        var destFiscal = await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.BranchId == destBranch.Id && f.TenantId == request.TenantId, cancellationToken);

        // Classificação Jurídica de Domínio
        var classification = _classificationService.Classify(
            request.TenantId,
            originBranch,
            originWarehouse,
            destBranch,
            destWarehouse,
            originFiscal,
            destFiscal);

        if (!classification.IsAllowed)
        {
            throw new InvalidOperationException($"Operação não permitida pelo classificador jurídico: {classification.Description} (Motivo: {classification.BlockReason})");
        }

        var transferId = Guid.NewGuid();
        var transferNumber = $"TR-{DateTimeOffset.UtcNow.Year}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}";

        var fiscalStatus = classification.RequiresFiscalDocument
            ? StockTransferConstants.FiscalStatusAwaitingIssue
            : StockTransferConstants.FiscalStatusNotRequired;

        var transfer = new StockTransfer
        {
            Id = transferId,
            TenantId = request.TenantId,
            TransferNumber = transferNumber,
            OriginBranchId = request.OriginBranchId,
            OriginWarehouseId = request.OriginWarehouseId,
            DestinationBranchId = request.DestinationBranchId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            LegalClassification = classification.Classification,
            Status = StockTransferConstants.StatusRequested,
            FiscalStatus = fiscalStatus,
            FiscalOperationNature = classification.RecommendedFiscalOperation,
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
                TenantId = request.TenantId,
                StockTransferId = transferId,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                RequestedQuantity = item.RequestedQuantity,
                ApprovedQuantity = 0,
                DispatchedQuantity = 0,
                ReceivedQuantity = 0,
                DamagedQuantity = 0,
                RejectedQuantity = 0,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        _dbContext.StockTransfers.Add(transfer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return transferId;
    }
}
