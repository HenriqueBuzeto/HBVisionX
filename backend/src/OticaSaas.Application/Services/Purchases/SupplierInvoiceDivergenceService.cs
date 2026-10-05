using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceDivergenceService : ISupplierInvoiceDivergenceService
    {
        private readonly AppDbContext _db;
        private readonly ISupplierInvoiceAuditService _auditService;

        public SupplierInvoiceDivergenceService(AppDbContext db, ISupplierInvoiceAuditService auditService)
        {
            _db = db;
            _auditService = auditService;
        }

        public async Task RunBilateralDivergenceEngineAsync(Guid tenantId, Guid invoiceId, Guid purchaseOrderId, CancellationToken cancellationToken)
        {
            var invoice = await _db.SupplierInvoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken);

            if (invoice == null)
            {
                throw new ArgumentException($"Supplier invoice {invoiceId} not found.");
            }

            var purchaseOrder = await _db.PurchaseOrders
                .Include(po => po.Items)
                .FirstOrDefaultAsync(po => po.TenantId == tenantId && po.Id == purchaseOrderId, cancellationToken);

            if (purchaseOrder == null)
            {
                throw new ArgumentException($"Purchase order {purchaseOrderId} not found.");
            }

            // Link PurchaseOrder to Invoice
            invoice.PurchaseOrderId = purchaseOrderId;
            await _db.SaveChangesAsync(cancellationToken);

            // Invalidate/delete any previous open, non-override divergences for this invoice version
            var oldDivergences = await _db.SupplierInvoiceDivergences
                .Where(d => d.TenantId == tenantId 
                    && d.SupplierInvoiceId == invoiceId 
                    && d.Status == "OPEN" 
                    && !d.WasOverride)
                .ToListAsync(cancellationToken);

            foreach (var old in oldDivergences)
            {
                old.InvalidatedAt = DateTimeOffset.UtcNow;
                old.InvalidatedReason = "Recalculated by bilateral divergence engine.";
                old.Status = "INVALIDATED";
            }

            bool hasCriticalDivergence = false;

            // 1. Check item-level divergences
            foreach (var item in invoice.Items)
            {
                if (item.ProductId == null)
                {
                    continue; // Skip items that are not mapped yet
                }

                // Find matching PO item by ProductId and ProductVariantId (if present)
                var poItem = purchaseOrder.Items
                    .FirstOrDefault(poi => poi.ProductId == item.ProductId 
                        && (item.ProductVariantId == null || poi.ProductVariantId == item.ProductVariantId));

                if (poItem == null)
                {
                    // Unexpected item divergence
                    var divergence = new SupplierInvoiceDivergence
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = invoice.BranchId,
                        SupplierInvoiceId = invoice.Id,
                        SupplierInvoiceItemId = item.Id,
                        PurchaseOrderId = purchaseOrder.Id,
                        DivergenceType = "UNEXPECTED_PRODUCT",
                        Severity = "CRITICAL",
                        ExpectedValue = "Not ordered",
                        ActualValue = item.Description,
                        DifferenceValue = item.ProductTotal,
                        DetectedAt = DateTimeOffset.UtcNow,
                        InvoiceVersion = invoice.Version
                    };
                    _db.SupplierInvoiceDivergences.Add(divergence);
                    hasCriticalDivergence = true;
                    continue;
                }

                // Associate PurchaseOrderItemId to item
                item.PurchaseOrderItemId = poItem.Id;

                // Compare unit price (UnitCost vs CommercialUnitValue)
                if (Math.Abs(poItem.UnitCost - item.CommercialUnitValue) > 0.01m)
                {
                    var divergence = new SupplierInvoiceDivergence
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = invoice.BranchId,
                        SupplierInvoiceId = invoice.Id,
                        SupplierInvoiceItemId = item.Id,
                        PurchaseOrderId = purchaseOrder.Id,
                        PurchaseOrderItemId = poItem.Id,
                        DivergenceType = "UNIT_PRICE_DISCREPANCY",
                        Severity = "CRITICAL",
                        ExpectedValue = poItem.UnitCost.ToString("F4"),
                        ActualValue = item.CommercialUnitValue.ToString("F4"),
                        DifferenceValue = item.CommercialUnitValue - poItem.UnitCost,
                        DetectedAt = DateTimeOffset.UtcNow,
                        InvoiceVersion = invoice.Version
                    };
                    _db.SupplierInvoiceDivergences.Add(divergence);
                    hasCriticalDivergence = true;
                }

                // Compare quantity (QuantityOrdered vs CalculatedStockQuantity)
                if (item.CalculatedStockQuantity > poItem.QuantityOrdered)
                {
                    var divergence = new SupplierInvoiceDivergence
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = invoice.BranchId,
                        SupplierInvoiceId = invoice.Id,
                        SupplierInvoiceItemId = item.Id,
                        PurchaseOrderId = purchaseOrder.Id,
                        PurchaseOrderItemId = poItem.Id,
                        DivergenceType = "QUANTITY_EXCEEDED",
                        Severity = "CRITICAL",
                        ExpectedValue = poItem.QuantityOrdered.ToString("F2"),
                        ActualValue = item.CalculatedStockQuantity.ToString("F2"),
                        DifferenceValue = item.CalculatedStockQuantity - poItem.QuantityOrdered,
                        DetectedAt = DateTimeOffset.UtcNow,
                        InvoiceVersion = invoice.Version
                    };
                    _db.SupplierInvoiceDivergences.Add(divergence);
                    hasCriticalDivergence = true;
                }
            }

            // 2. Compare Total Invoice Value
            decimal expectedTotal = purchaseOrder.TotalAmount; // purchaseOrder.TotalAmount
            if (invoice.InvoiceTotal > expectedTotal)
            {
                var divergence = new SupplierInvoiceDivergence
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = invoice.BranchId,
                    SupplierInvoiceId = invoice.Id,
                    PurchaseOrderId = purchaseOrder.Id,
                    DivergenceType = "TOTAL_AMOUNT_EXCEEDED",
                    Severity = "WARNING",
                    ExpectedValue = expectedTotal.ToString("F2"),
                    ActualValue = invoice.InvoiceTotal.ToString("F2"),
                    DifferenceValue = invoice.InvoiceTotal - expectedTotal,
                    DetectedAt = DateTimeOffset.UtcNow,
                    InvoiceVersion = invoice.Version
                };
                _db.SupplierInvoiceDivergences.Add(divergence);
            }

            await _db.SaveChangesAsync(cancellationToken);

            // Update Invoice Status if critical divergence detected
            if (invoice.Status != "SUPPLIER_REVIEW_REQUIRED" && invoice.Status != "PENDING_MAPPING")
            {
                string previousStatus = invoice.Status;
                string newStatus = hasCriticalDivergence ? "DIVERGENT" : "READY";

                if (previousStatus != newStatus)
                {
                    invoice.Status = newStatus;
                    await _db.SaveChangesAsync(cancellationToken);

                    await _auditService.LogStatusTransitionAsync(
                        tenantId,
                        invoice.Id,
                        previousStatus,
                        newStatus,
                        Guid.Empty,
                        "Verificação trilateral de divergências executada.",
                        cancellationToken);
                }
            }
        }

        public async Task ResolveDivergenceAsync(
            Guid tenantId,
            Guid divergenceId,
            string resolutionType,
            string reason,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var divergence = await _db.SupplierInvoiceDivergences
                .Include(d => d.SupplierInvoice)
                .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == divergenceId, cancellationToken);

            if (divergence == null)
            {
                throw new ArgumentException("Divergence not found.");
            }

            divergence.Status = "RESOLVED";
            divergence.ResolutionType = resolutionType;
            divergence.ResolutionReason = reason;
            divergence.ResolvedBy = userId;
            divergence.ResolvedAt = DateTimeOffset.UtcNow;
            divergence.WasOverride = true;

            await _db.SaveChangesAsync(cancellationToken);

            // Recheck if all critical divergences are resolved to transition invoice back to READY
            if (divergence.SupplierInvoice != null)
            {
                var invoice = divergence.SupplierInvoice;
                var anyCriticalLeft = await _db.SupplierInvoiceDivergences
                    .AnyAsync(d => d.TenantId == tenantId 
                        && d.SupplierInvoiceId == invoice.Id 
                        && d.Status == "OPEN" 
                        && d.Severity == "CRITICAL", cancellationToken);

                if (!anyCriticalLeft && invoice.Status == "DIVERGENT")
                {
                    string previousStatus = invoice.Status;
                    invoice.Status = "READY";
                    await _db.SaveChangesAsync(cancellationToken);

                    await _auditService.LogStatusTransitionAsync(
                        tenantId,
                        invoice.Id,
                        previousStatus,
                        "READY",
                        userId,
                        "Todas as divergências críticas foram resolvidas/aprovadas manualmente.",
                        cancellationToken);
                }
            }
        }
    }
}
