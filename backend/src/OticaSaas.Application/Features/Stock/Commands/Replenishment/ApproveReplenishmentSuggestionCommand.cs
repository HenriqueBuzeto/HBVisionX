using System;
using System.Linq;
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

namespace OticaSaas.Application.Features.Stock.Commands.Replenishment;

public class ApproveReplenishmentSuggestionCommand : IRequest<ReplenishmentDecision>
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public ApproveReplenishmentSuggestionDto Dto { get; set; } = null!;
}

public class ApproveReplenishmentSuggestionCommandHandler : IRequestHandler<ApproveReplenishmentSuggestionCommand, ReplenishmentDecision>
{
    private readonly AppDbContext _dbContext;

    public ApproveReplenishmentSuggestionCommandHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReplenishmentDecision> Handle(ApproveReplenishmentSuggestionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        if (dto.Quantity <= 0)
            throw new ValidationException("A quantidade aprovada deve ser maior que zero.");

        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.Id == dto.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), dto.ProductId);

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.Id == dto.BranchId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), dto.BranchId);

        var policy = await _dbContext.ReplenishmentPolicies
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.BranchId == dto.BranchId && p.ProductId == dto.ProductId, cancellationToken);

        var decision = new ReplenishmentDecision
        {
            TenantId = request.TenantId,
            BranchId = dto.BranchId,
            ProductId = dto.ProductId,
            PolicyId = policy?.Id,
            SuggestionType = dto.ActionType.ToUpperInvariant(),
            SuggestedQuantity = dto.Quantity,
            ApprovedQuantity = dto.Quantity,
            Status = ReplenishmentConstants.DecisionStatusApproved,
            SourceBranchId = dto.SourceBranchId,
            SupplierId = dto.PreferredSupplierId ?? policy?.PreferredSupplierId,
            Reason = dto.Notes ?? "Sugestão aprovada pelo gestor de estoque",
            DecidedByUserId = request.UserId,
            DecidedAt = DateTimeOffset.UtcNow,
            CreatedBy = request.UserId,
            UpdatedBy = request.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        // Integração Oficial com o Módulo de Compras (BUY)
        if (dto.ActionType.Equals("BUY", StringComparison.OrdinalIgnoreCase))
        {
            var supplierId = dto.PreferredSupplierId ?? policy?.PreferredSupplierId;
            if (!supplierId.HasValue)
            {
                // Busca primeiro fornecedor ativo do tenant como fallback
                var defaultSupplier = await _dbContext.Suppliers
                    .FirstOrDefaultAsync(s => s.TenantId == request.TenantId && s.DeletedAt == null, cancellationToken);
                supplierId = defaultSupplier?.Id;
            }

            if (supplierId.HasValue)
            {
                var po = new PurchaseOrder
                {
                    TenantId = request.TenantId,
                    BranchId = dto.BranchId,
                    SupplierId = supplierId.Value,
                    OrderNumber = $"PO-REP-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                    OrderType = "STOCK_PRODUCT",
                    Priority = "NORMAL",
                    BuyerId = request.UserId,
                    IssuedAt = DateTimeOffset.UtcNow,
                    InternalNotes = $"Pedido gerado automaticamente pela Reposição Inteligente de Estoque. Motivo: {dto.Notes}",
                    Status = PurchaseOrderStatus.Draft,
                    CreatedBy = request.UserId,
                    UpdatedBy = request.UserId,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                var poItem = new PurchaseOrderItem
                {
                    TenantId = request.TenantId,
                    PurchaseOrderId = po.Id,
                    ProductId = product.Id,
                    Description = product.Name,
                    QuantityOrdered = dto.Quantity,
                    UnitCost = product.Cost ?? 0m,
                    TotalCost = (product.Cost ?? 0m) * dto.Quantity,
                    CreatedBy = request.UserId,
                    UpdatedBy = request.UserId,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                po.Items.Add(poItem);
                po.RecalculateTotals();

                _dbContext.PurchaseOrders.Add(po);
                decision.GeneratedPurchaseOrderId = po.Id;
            }
        }
        // Integração Oficial com o Módulo de Transferências entre Filiais (TRANSFER)
        else if (dto.ActionType.Equals("TRANSFER", StringComparison.OrdinalIgnoreCase))
        {
            if (!dto.SourceBranchId.HasValue)
                throw new ValidationException("A filial de origem é obrigatória para transferências.");

            var sourceBranch = await _dbContext.Branches
                .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.Id == dto.SourceBranchId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Branch), dto.SourceBranchId.Value);

            // Validação jurídica obrigatória: Mesma PJ
            var sourceCnpjRoot = CnpjValidator.ExtractRoot(sourceBranch.Cnpj);
            var destCnpjRoot = CnpjValidator.ExtractRoot(branch.Cnpj);

            if (string.IsNullOrEmpty(sourceCnpjRoot) || string.IsNullOrEmpty(destCnpjRoot) ||
                !string.Equals(sourceCnpjRoot, destCnpjRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Transferência automática bloqueada: Os estabelecimentos possuem CNPJs com raízes jurídicas distintas. É exigido fluxo de venda intercompany.");
            }

            // Busca depósitos ativos padrão de cada filial
            var sourceWarehouse = await _dbContext.Warehouses
                .FirstOrDefaultAsync(w => w.TenantId == request.TenantId && w.BranchId == sourceBranch.Id && w.IsActive, cancellationToken)
                ?? throw new ValidationException("A filial de origem não possui um depósito padrão ativo.");

            var destWarehouse = await _dbContext.Warehouses
                .FirstOrDefaultAsync(w => w.TenantId == request.TenantId && w.BranchId == branch.Id && w.IsActive, cancellationToken)
                ?? throw new ValidationException("A filial de destino não possui um depósito padrão ativo.");

            var transfer = new StockTransfer
            {
                TenantId = request.TenantId,
                TransferNumber = $"TR-REP-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                OriginBranchId = sourceBranch.Id,
                OriginWarehouseId = sourceWarehouse.Id,
                DestinationBranchId = branch.Id,
                DestinationWarehouseId = destWarehouse.Id,
                LegalClassification = StockTransferConstants.ClassificationSameOwnerTransfer,
                Status = StockTransferConstants.StatusRequested,
                FiscalStatus = StockTransferConstants.FiscalStatusAwaitingIssue,
                RequestedBy = request.UserId,
                RequestedAt = DateTimeOffset.UtcNow,
                Reason = "Abastecimento inteligente de estoque sugerido pelo sistema.",
                Notes = dto.Notes,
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
            decision.GeneratedStockTransferId = transfer.Id;
        }

        _dbContext.ReplenishmentDecisions.Add(decision);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return decision;
    }
}
