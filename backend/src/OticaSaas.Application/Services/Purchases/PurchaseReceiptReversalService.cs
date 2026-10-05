using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public class PurchaseReceiptReversalService : IPurchaseReceiptReversalService
{
    private readonly AppDbContext _context;
    private readonly IStockMovementService _stockMovementService;

    public PurchaseReceiptReversalService(AppDbContext context, IStockMovementService stockMovementService)
    {
        _context = context;
        _stockMovementService = stockMovementService;
    }

    public async Task ReverseReceiptAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var receipt = await _context.PurchaseReceipts
                .Include(r => r.Items)
                .ThenInclude(i => i.Dispositions)
                .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

            if (receipt == null) throw new InvalidOperationException("Recebimento não encontrado.");
            if (receipt.Status != PurchaseReceiptStatus.Posted)
                throw new InvalidOperationException("Somente recebimentos efetivados (POSTED) podem ser revertidos.");

            // Check if already reversed
            var existingReversal = await _context.PurchaseReceiptReversals
                .FirstOrDefaultAsync(rev => rev.PurchaseReceiptId == receiptId && rev.Status == "POSTED", cancellationToken);
            if (existingReversal != null)
                throw new InvalidOperationException("Este recebimento já foi revertido.");

            // 1. Lock PurchaseOrder if exists
            PurchaseOrder? order = null;
            if (receipt.PurchaseOrderId.HasValue)
            {
                order = await _context.PurchaseOrders
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == receipt.PurchaseOrderId.Value, cancellationToken);

                if (order == null) throw new InvalidOperationException("Pedido de compra associado não encontrado.");
                order.Version += 1;
            }

            var reversalId = Guid.NewGuid();
            var reversalRecord = new PurchaseReceiptReversal
            {
                Id = reversalId,
                TenantId = receipt.TenantId,
                PurchaseReceiptId = receiptId,
                PostingId = Guid.NewGuid(),
                Reason = reason,
                ExecutedBy = userId,
                ExecutedAt = DateTimeOffset.UtcNow,
                Status = "POSTED"
            };
            _context.PurchaseReceiptReversals.Add(reversalRecord);

            // 2. Sort dispositions to lock deterministically
            var sortedDispositions = receipt.Items
                .SelectMany(i => i.Dispositions.Select(d => new { Item = i, Disp = d }))
                .OrderBy(x => x.Disp.WarehouseId)
                .ThenBy(x => x.Item.ProductId)
                .ThenBy(x => x.Item.ProductVariantId)
                .ToList();

            foreach (var gd in sortedDispositions)
            {
                var item = gd.Item;
                var disp = gd.Disp;

                if (disp.DispositionType == "REFUSED_AT_DOCK") continue;

                var warehouseId = disp.WarehouseId ?? throw new InvalidOperationException("Depósito de destino é inválido.");

                decimal qtyInStockUnit = disp.Quantity * item.ConversionFactor;

                decimal physicalDelta = 0;
                decimal quarantineDelta = 0;

                if (disp.DispositionType == "ACCEPTED")
                {
                    physicalDelta = -qtyInStockUnit;
                }
                else if (disp.DispositionType == "QUARANTINED")
                {
                    physicalDelta = -qtyInStockUnit;
                    quarantineDelta = -qtyInStockUnit;
                }

                var request = new StockMovementRequestDto
                {
                    TenantId = receipt.TenantId,
                    BranchId = receipt.BranchId,
                    WarehouseId = warehouseId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    
                    MovementType = StockMovementTypes.PurchaseReceiptReversal,
                    PhysicalDelta = physicalDelta,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    QuarantineDelta = quarantineDelta,
                    
                    ReferenceType = "PurchaseReceiptItem",
                    ReferenceId = item.Id,
                    SourceModule = "purchases",
                    Reason = $"Estorno de recebimento {receipt.ReceiptNumber} por motivo: {reason}",
                    UserId = userId,
                    PostingId = $"REVERSE:{reversalId}:{item.Id}:{disp.Id}:{warehouseId}",
                    ReversalOfMovementId = null // Could link original movement if loaded
                };

                var result = await _stockMovementService.RecordMovementAsync(request, cancellationToken);
                
                if (!result.Success)
                {
                    if (result.ErrorCode == "ALREADY_PROCESSED")
                    {
                        continue;
                    }
                    throw new InvalidOperationException(result.ErrorMessage ?? $"Erro ao estornar o estoque para o item {item.Description}.");
                }

                // Revert QuantityReceived in order item
                if (disp.DispositionType == "ACCEPTED" && item.PurchaseOrderItemId.HasValue)
                {
                    var orderItem = order?.Items.FirstOrDefault(oi => oi.Id == item.PurchaseOrderItemId.Value);
                    if (orderItem != null)
                    {
                        orderItem.QuantityReceived = Math.Max(0, orderItem.QuantityReceived - disp.Quantity);
                    }
                }
            }

            // Recalculate status of PurchaseOrder
            if (order != null)
            {
                decimal totalReceived = order.Items.Sum(oi => oi.QuantityReceived);
                if (totalReceived == 0)
                {
                    order.Status = order.PreReceivingStatus ?? PurchaseOrderStatus.Approved;
                    order.PreReceivingStatus = null; // Clean pre-receiving snapshot
                }
                else
                {
                    bool allReceived = true;
                    foreach (var oi in order.Items)
                    {
                        var pending = oi.QuantityOrdered - oi.QuantityReceived - oi.QuantityCanceled;
                        if (pending > 0)
                        {
                            allReceived = false;
                        }
                    }
                    order.Status = allReceived ? PurchaseOrderStatus.FullyReceived : PurchaseOrderStatus.PartiallyReceived;
                }
            }

            // History Log
            var history = new PurchaseReceiptStatusHistory
            {
                TenantId = receipt.TenantId,
                PurchaseReceiptId = receiptId,
                PreviousStatus = receipt.Status.ToString(),
                NextStatus = PurchaseReceiptStatus.Reversed.ToString(),
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = $"Recebimento estornado. Motivo: {reason}",
                ReceiptVersion = receipt.Version
            };
            _context.PurchaseReceiptStatusHistories.Add(history);

            receipt.Status = PurchaseReceiptStatus.Reversed;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
