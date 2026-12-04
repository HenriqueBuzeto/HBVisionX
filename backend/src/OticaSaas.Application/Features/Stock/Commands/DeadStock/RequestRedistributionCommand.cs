using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.DeadStock;

public class RequestRedistributionCommand : IRequest<StockTransfer>
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public RequestRedistributionDto Dto { get; set; } = null!;
}

public class RequestRedistributionCommandHandler : IRequestHandler<RequestRedistributionCommand, StockTransfer>
{
    private readonly AppDbContext _dbContext;

    public RequestRedistributionCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockTransfer> Handle(RequestRedistributionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        if (dto.Quantity <= 0)
            throw new ValidationException("A quantidade a remanejar deve ser maior que zero.");

        if (dto.SourceBranchId == dto.TargetBranchId)
            throw new ValidationException("A filial de origem e destino devem ser diferentes.");

        var sourceBranch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.Id == dto.SourceBranchId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), dto.SourceBranchId);

        var targetBranch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.Id == dto.TargetBranchId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), dto.TargetBranchId);

        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.Id == dto.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), dto.ProductId);

        // Validação jurídica de titularidade
        var sourceCnpjRoot = CnpjValidator.ExtractRoot(sourceBranch.Cnpj);
        var targetCnpjRoot = CnpjValidator.ExtractRoot(targetBranch.Cnpj);

        if (string.IsNullOrEmpty(sourceCnpjRoot) || string.IsNullOrEmpty(targetCnpjRoot) ||
            !string.Equals(sourceCnpjRoot, targetCnpjRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Transferência automática bloqueada: Os estabelecimentos possuem CNPJs com raízes jurídicas distintas. É exigido fluxo de venda comercial intercompany.");
        }

        // Validação de saldo disponível na origem
        var balance = await _dbContext.StockBalances
            .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.BranchId == sourceBranch.Id && b.ProductId == product.Id, cancellationToken);

        var avail = balance != null ? Math.Max(0m, balance.PhysicalQuantity - balance.ReservedQuantity - balance.BlockedQuantity - balance.QuarantineQuantity) : 0m;
        if (avail < dto.Quantity)
        {
            throw new ValidationException($"Saldo elegível insuficiente na filial de origem ({avail} un disponíveis).");
        }

        // Depósitos padrão
        var sourceWarehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.TenantId == request.TenantId && w.BranchId == sourceBranch.Id && w.IsActive, cancellationToken)
            ?? throw new ValidationException("A filial de origem não possui um depósito padrão ativo.");

        var targetWarehouse = await _dbContext.Warehouses
            .FirstOrDefaultAsync(w => w.TenantId == request.TenantId && w.BranchId == targetBranch.Id && w.IsActive, cancellationToken)
            ?? throw new ValidationException("A filial de destino não possui um depósito padrão ativo.");

        // Cria a transferência oficial
        var transfer = new StockTransfer
        {
            TenantId = request.TenantId,
            TransferNumber = $"TR-RED-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}",
            OriginBranchId = sourceBranch.Id,
            OriginWarehouseId = sourceWarehouse.Id,
            DestinationBranchId = targetBranch.Id,
            DestinationWarehouseId = targetWarehouse.Id,
            LegalClassification = StockTransferConstants.ClassificationSameOwnerTransfer,
            Status = StockTransferConstants.StatusRequested,
            FiscalStatus = StockTransferConstants.FiscalStatusAwaitingIssue,
            RequestedBy = request.UserId,
            RequestedAt = DateTimeOffset.UtcNow,
            Reason = "Redistribuição de produto parado para filial com demanda.",
            Notes = dto.Justification ?? "Remanejamento inteligente de estoque ocioso.",
            CreatedBy = request.UserId,
            UpdatedBy = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var transferItem = new StockTransferItem
        {
            TenantId = request.TenantId,
            StockTransferId = transfer.Id,
            ProductId = product.Id,
            RequestedQuantity = dto.Quantity,
            ApprovedQuantity = dto.Quantity,
            UnitCost = product.Cost,
            CreatedBy = request.UserId,
            UpdatedBy = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        transfer.Items.Add(transferItem);
        _dbContext.StockTransfers.Add(transfer);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return transfer;
    }
}
