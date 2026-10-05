using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class PrepareReceiptService : IPrepareReceiptService
    {
        private readonly AppDbContext _db;
        private readonly IPurchaseReceiptNumberGenerator _receiptNumberGenerator;
        private readonly ISupplierInvoiceAuditService _auditService;

        public PrepareReceiptService(
            AppDbContext db,
            IPurchaseReceiptNumberGenerator receiptNumberGenerator,
            ISupplierInvoiceAuditService auditService)
        {
            _db = db;
            _receiptNumberGenerator = receiptNumberGenerator;
            _auditService = auditService;
        }

        public async Task<PurchaseReceipt> PrepareReceiptAsync(
            Guid tenantId,
            Guid invoiceId,
            List<PrepareReceiptItemQuantityDto>? itemsToPrepare,
            Guid userId,
            CancellationToken cancellationToken)
        {
            // 1. Load and validate invoice
            var invoice = await _db.SupplierInvoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken);

            if (invoice == null)
            {
                throw new ArgumentException($"Supplier invoice {invoiceId} not found.");
            }

            if (invoice.Status != "READY" && invoice.Status != "RECEIPT_PREPARED")
            {
                throw new InvalidOperationException($"Cannot prepare receipt. Invoice must be in READY or RECEIPT_PREPARED status (current status: {invoice.Status}).");
            }

            // Check for existing draft receipt to support idempotency (only when preparing full invoice)
            if (itemsToPrepare == null)
            {
                var existingReceipt = await _db.PurchaseReceipts
                    .FirstOrDefaultAsync(r => r.TenantId == tenantId 
                        && r.SupplierInvoiceId == invoiceId 
                        && r.Status == PurchaseReceiptStatus.Draft, cancellationToken);
                if (existingReceipt != null)
                {
                    return existingReceipt;
                }
            }

            // 2. Generate receipt number
            string receiptNumber = await _receiptNumberGenerator.GenerateReceiptNumberAsync(
                tenantId,
                invoice.BranchId,
                DateTime.UtcNow.Year,
                cancellationToken);

            // 3. Create Draft PurchaseReceipt (zero physical & financial movement)
            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = invoice.BranchId,
                SourceType = "PURCHASE_ORDER",
                PurchaseOrderId = invoice.PurchaseOrderId,
                SupplierInvoiceId = invoice.Id,
                ReceiptNumber = receiptNumber,
                Status = PurchaseReceiptStatus.Draft, // Zero physical & financial impact: status remains Draft
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            _db.PurchaseReceipts.Add(receipt);

            bool hasItemsAdded = false;

            // 4. Add Receipt Items
            foreach (var item in invoice.Items)
            {
                if (!item.ProductId.HasValue)
                {
                    throw new InvalidOperationException($"Invoice item {item.ItemNumber} must be mapped to a product before preparing receipt.");
                }

                // Calculate already prepared quantities across other non-cancelled receipts for this invoice item
                decimal alreadyPrepared = await _db.PurchaseReceiptItems
                    .Where(ri => ri.TenantId == tenantId 
                        && ri.ProductId == item.ProductId.Value
                        && ri.PurchaseReceipt!.SupplierInvoiceId == invoiceId)
                    .SumAsync(ri => ri.QuantityInStockUnit, cancellationToken);

                decimal fiscalStockQty = item.CalculatedStockQuantity;
                decimal remainingQty = Math.Max(0, fiscalStockQty - alreadyPrepared);

                decimal qtyToPrepare = remainingQty;

                if (itemsToPrepare != null)
                {
                    var partialRequest = itemsToPrepare.FirstOrDefault(x => x.InvoiceItemId == item.Id);
                    if (partialRequest != null)
                    {
                        qtyToPrepare = partialRequest.QuantityToPrepare;
                        if (qtyToPrepare > remainingQty)
                        {
                            throw new InvalidOperationException($"Prepared quantity for item {item.ItemNumber} ({qtyToPrepare}) exceeds remaining un-prepared quantity ({remainingQty}). Already prepared: {alreadyPrepared}.");
                        }
                    }
                    else
                    {
                        // If partial list specified but this item not in it, we don't prepare it for this receipt
                        continue;
                    }
                }

                if (qtyToPrepare <= 0)
                {
                    continue;
                }

                var receiptItem = new PurchaseReceiptItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseReceiptId = receipt.Id,
                    PurchaseOrderItemId = item.PurchaseOrderItemId,
                    ProductId = item.ProductId.Value,
                    ProductVariantId = item.ProductVariantId,
                    SupplierProductCode = item.SupplierProductCode,
                    Description = item.Description,
                    PurchaseUnitOfMeasure = item.CommercialUnit,
                    StockUnitOfMeasure = item.StockUnit,
                    ConversionFactor = item.ConversionFactorSnapshot,
                    ExpectedUnitCost = item.CommercialUnitValue,
                    QuantityPhysicallyReceived = 0, // No physical movement yet
                    QuantityInStockUnit = qtyToPrepare // Set the stock-unit quantity prepared for this draft
                };

                _db.PurchaseReceiptItems.Add(receiptItem);
                hasItemsAdded = true;
            }

            if (!hasItemsAdded)
            {
                throw new InvalidOperationException("No items with remaining quantities were selected or available to prepare.");
            }

            // 5. Transition invoice status to RECEIPT_PREPARED
            string previousStatus = invoice.Status;
            invoice.Status = "RECEIPT_PREPARED";

            await _db.SaveChangesAsync(cancellationToken);

            await _auditService.LogStatusTransitionAsync(
                tenantId,
                invoice.Id,
                previousStatus,
                "RECEIPT_PREPARED",
                userId,
                $"Draft receipt prepared successfully: {receiptNumber}",
                cancellationToken);

            return receipt;
        }
    }
}
