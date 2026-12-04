using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Returns.Handlers;

public class ProcessReturnCommandHandler : IRequestHandler<Commands.ProcessReturnCommand, Unit>
{
    private readonly AppDbContext _context;
    private readonly IStockMovementService _stockMovementService;
    private readonly ISender _mediator;

    public ProcessReturnCommandHandler(AppDbContext context, IStockMovementService stockMovementService, ISender mediator)
    {
        _context = context;
        _stockMovementService = stockMovementService;
        _mediator = mediator;
    }

    public async Task<Unit> Handle(Commands.ProcessReturnCommand request, CancellationToken cancellationToken)
    {
        var ret = await _context.Returns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == request.ReturnId && r.TenantId == request.TenantId, cancellationToken);

        if (ret == null)
            throw new NotFoundException(nameof(Return), request.ReturnId);

        if (ret.Version != request.Version)
            throw new ConcurrencyException("A devolução foi alterada por outro usuário.");

        if (ret.Status != ReturnStatus.Draft && ret.Status != ReturnStatus.PendingApproval)
            throw new ValidationException($"Não é possível processar uma devolução com status {ret.Status}.");

        using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

        // 1. Estoque
        foreach (var item in ret.Items)
        {
            if (item.InventoryDisposition == InventoryDisposition.Restock || item.InventoryDisposition == InventoryDisposition.Quarantine)
            {
                var stockRequest = new StockMovementRequestDto
                {
                    TenantId = ret.TenantId,
                    BranchId = ret.BranchId,
                    WarehouseId = ret.BranchId, // Assuming local branch warehouse
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    MovementType = "RETURN",
                    ReferenceType = "Return",
                    ReferenceId = ret.Id,
                    SourceModule = "Commercial",
                    Reason = "Devolução de Venda",
                    UserId = request.UserId,
                    PostingId = $"RET-{ret.Id}-{item.Id}",
                    
                    PhysicalDelta = item.InventoryDisposition == InventoryDisposition.Restock ? item.Quantity : 0,
                    QuarantineDelta = item.InventoryDisposition == InventoryDisposition.Quarantine ? item.Quantity : 0,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    UnitCost = item.HistoricalUnitCost,
                    ValuationSource = item.HistoricalUnitCost.HasValue ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE"
                };

                await _stockMovementService.RecordMovementAsync(stockRequest, cancellationToken);
            }
        }

        // 2. Financeiro (Mock / integration point - create payable/refund)
        // Here we just mark status. Actual financial integration would depend on FinancialReceivable reversal logic
        // As requested: "Tratar refund explicitamente. Separar refund requested, refunded..."
        if (ret.TotalRefundAmount > 0)
        {
            ret.RefundStatus = RefundStatus.RefundRequested;
        }

        // 3. Comissões (Reversal)
        var totalReversal = ret.Items.Sum(i => i.RefundAmount);
        if (totalReversal > 0)
        {
            var revCmd = new Commissions.Commands.ReverseCommissionCommand
            {
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                OriginalSaleId = ret.OriginalSaleId,
                SourceReturnId = ret.Id,
                AdjustmentType = "RETURN",
                IdempotencyKey = $"COMM_REV_{ret.Id}"
            };
            await _mediator.Send(revCmd, cancellationToken);
        }
        
        // 3.1 Vales-presente (Reversal)
        var gcRevCmd = new GiftCards.Commands.ReverseGiftCardCommand
        {
            TenantId = request.TenantId,
            SaleId = ret.OriginalSaleId,
            IdempotencyKey = $"GC_REV_{ret.Id}"
        };
        await _mediator.Send(gcRevCmd, cancellationToken);
        
        // 3.2 Metas (Reduction)
        var goalCompetency = ret.CreatedAt.ToString("yyyy-MM");
        var goalCmd = new SalesGoals.Commands.UpdateSalesGoalProgressCommand
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            SellerId = ret.SellerId != Guid.Empty ? ret.SellerId : (Guid?)null,
            SellerUserId = ret.SellerId != Guid.Empty ? ret.SellerId : request.UserId,
            CompetencyPeriod = goalCompetency,
            Date = DateTimeOffset.UtcNow,
            DeltaAmount = -ret.Items.Sum(i => i.RefundAmount),
            SourceReturnId = ret.Id,
            ReferenceId = ret.Id,
            ReferenceType = "RETURN",
            Reason = $"Estorno automático por Devolução {ret.ReturnNumber}",
            IdempotencyKey = $"GOAL_RET_{ret.Id}"
        };
        await _mediator.Send(goalCmd, cancellationToken);
        
        // Exchange Flow - Create Replacement SalesOrder
        if (request.CreateExchangeSalesOrder)
        {
            var createOrderCommand = new SalesOrders.Commands.CreateSalesOrderCommand
            {
                TenantId = request.TenantId,
                BranchId = request.BranchId,
                CustomerId = ret.CustomerId,
                Notes = $"Pedido de Troca gerado a partir da Devolução {ret.ReturnNumber}",
            };
            
            // Re-add the same products to the draft replacement order
            // Front-end or operator would normally refine it, but this links the exchange explicitly
            foreach(var item in ret.Items)
            {
                createOrderCommand.Items.Add(new SalesOrders.DTOs.SalesOrderItemDto
                {
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPriceSnapshot, // Can be adjusted by rules
                    DiscountAmount = 0
                });
            }
            
            var replacementOrderId = await _mediator.Send(createOrderCommand, cancellationToken);
            ret.ReplacementSalesOrderId = replacementOrderId;
        }

        // 4. Update status and OCC
        ret.Status = ReturnStatus.Completed;
        ret.Version++;

        ret.AddEvent(new ReturnEventLog
        {
            ReturnId = ret.Id,
            BranchId = request.BranchId,
            TenantId = request.TenantId,
            UserId = request.UserId,
            EventType = "PROCESSED",
            FromStatus = ReturnStatus.Draft,
            ToStatus = ReturnStatus.Completed,
            Reason = "Processamento concluído com integrações de estoque/financeiro."
        });

        await _context.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
