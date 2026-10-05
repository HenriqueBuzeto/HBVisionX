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

public class PurchaseReceiptPostingService : IPurchaseReceiptPostingService
{
    private readonly AppDbContext _context;
    private readonly IStockMovementService _stockMovementService;

    public PurchaseReceiptPostingService(AppDbContext context, IStockMovementService stockMovementService)
    {
        _context = context;
        _stockMovementService = stockMovementService;
    }

    public async Task PostReceiptAsync(Guid receiptId, Guid userId, CancellationToken cancellationToken)
    {
        var receipt = await _context.PurchaseReceipts
            .Include(r => r.Items)
            .ThenInclude(i => i.Dispositions)
            .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

        if (receipt == null) throw new InvalidOperationException("Recebimento não encontrado.");
        if (receipt.Status != PurchaseReceiptStatus.ReadyToPost)
            throw new InvalidOperationException("O recebimento não está pronto para postagem.");

        if (receipt.SourceType == PurchaseReceiptSourceTypes.SupplierInvoice)
        {
            throw new PurchaseReceiptSourceNotEnabledException("Postagem de recebimentos com origem de NF-e (XML) não é permitida nesta fase.");
        }

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // 1. Lock PurchaseOrder if exists
            PurchaseOrder? order = null;
            if (receipt.PurchaseOrderId.HasValue)
            {
                order = await _context.PurchaseOrders
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == receipt.PurchaseOrderId.Value, cancellationToken);

                if (order == null) throw new InvalidOperationException("Pedido de compra associado não encontrado.");
                
                // Concurrency token validation
                _context.Entry(order).Property("Version").OriginalValue = order.Version;
                order.Version += 1;
            }

            // 2. Order items and dispositions to avoid deadlocks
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

                var warehouseId = disp.WarehouseId ?? throw new InvalidOperationException("Depósito de destino é obrigatório.");

                // Verify warehouse exists
                var warehouse = await _context.Warehouses
                    .FirstOrDefaultAsync(w => w.Id == warehouseId, cancellationToken);
                if (warehouse == null) throw new InvalidOperationException($"Depósito {warehouseId} não encontrado.");

                if (disp.DispositionType == "QUARANTINED" && warehouse.Type != "QUARANTINE")
                    throw new InvalidOperationException("Destinação de quarentena deve utilizar depósito do tipo QUARANTINE.");

                decimal qtyInStockUnit = disp.Quantity * item.ConversionFactor;
                
                decimal physicalDelta = 0;
                decimal quarantineDelta = 0;

                if (disp.DispositionType == "ACCEPTED")
                {
                    physicalDelta = qtyInStockUnit;
                }
                else if (disp.DispositionType == "QUARANTINED")
                {
                    physicalDelta = qtyInStockUnit;
                    quarantineDelta = qtyInStockUnit; // We treat quarantine as its own bucket
                }

                // Buscar prioritariamente FinalUnitCost de PurchaseReconciliationItem finalizado/calculado
                decimal? incomingUnitCost = null;
                string? valuationSource = null;

                var reconItem = await _context.PurchaseReconciliationItems
                    .Where(ri => ri.TenantId == receipt.TenantId 
                              && ri.ProductId == item.ProductId
                              && ri.ProductVariantId == item.ProductVariantId
                              && ri.FinalUnitCost > 0)
                    .OrderByDescending(ri => ri.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (reconItem != null && reconItem.FinalUnitCost > 0)
                {
                    incomingUnitCost = reconItem.FinalUnitCost;
                    valuationSource = "PURCHASE_RECONCILIATION";
                }

                var request = new StockMovementRequestDto
                {
                    TenantId = receipt.TenantId,
                    BranchId = receipt.BranchId,
                    WarehouseId = warehouseId,
                    ProductId = item.ProductId,
                    ProductVariantId = item.ProductVariantId,
                    
                    MovementType = StockMovementTypes.PurchaseReceipt,
                    PhysicalDelta = physicalDelta,
                    ReservedDelta = 0,
                    BlockedDelta = 0,
                    QuarantineDelta = quarantineDelta,
                    UnitCost = incomingUnitCost,
                    ValuationSource = valuationSource,
                    
                    ReferenceType = "PurchaseReceiptItem",
                    ReferenceId = item.Id,
                    SourceModule = "purchases",
                    Reason = $"Disposição {disp.DispositionType} do recebimento {receipt.ReceiptNumber}",
                    UserId = userId,
                    PostingId = $"POST:{receipt.Id}:{item.Id}:{disp.Id}:{warehouseId}"
                };

                var result = await _stockMovementService.RecordMovementAsync(request, cancellationToken);
                if (!result.Success)
                {
                    if (result.ErrorCode == "ALREADY_PROCESSED")
                    {
                        continue;
                    }
                    throw new InvalidOperationException(result.ErrorMessage ?? "Erro ao deduzir o estoque.");
                }

                // Update PurchaseOrderItem QuantityReceived ONLY for ACCEPTED
                if (disp.DispositionType == "ACCEPTED" && item.PurchaseOrderItemId.HasValue)
                {
                    var orderItem = order?.Items.FirstOrDefault(oi => oi.Id == item.PurchaseOrderItemId.Value);
                    if (orderItem != null)
                    {
                        orderItem.QuantityReceived += disp.Quantity;
                    }
                }
            }

            // Recalculate PurchaseOrder Status
            if (order != null)
            {
                // Preserve PreReceivingStatus on first receiving
                if (!order.PreReceivingStatus.HasValue)
                {
                    order.PreReceivingStatus = order.Status;
                }

                bool allReceived = true;
                bool partialReceived = false;

                foreach (var oi in order.Items)
                {
                    var pending = oi.QuantityOrdered - oi.QuantityReceived - oi.QuantityCanceled;
                    if (pending > 0)
                    {
                        allReceived = false;
                    }
                    if (oi.QuantityReceived > 0)
                    {
                        partialReceived = true;
                    }
                }

                if (allReceived)
                {
                    order.Status = PurchaseOrderStatus.FullyReceived;
                }
                else if (partialReceived)
                {
                    order.Status = PurchaseOrderStatus.PartiallyReceived;
                }
            }

            // History Log
            var history = new PurchaseReceiptStatusHistory
            {
                TenantId = receipt.TenantId,
                PurchaseReceiptId = receiptId,
                PreviousStatus = receipt.Status.ToString(),
                NextStatus = PurchaseReceiptStatus.Posted.ToString(),
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = "Efetivação de mercadorias no estoque.",
                ReceiptVersion = receipt.Version
            };
            _context.PurchaseReceiptStatusHistories.Add(history);

            receipt.Status = PurchaseReceiptStatus.Posted;
            receipt.ReceivedAt = DateTimeOffset.UtcNow;
            receipt.ReceivedById = userId;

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
