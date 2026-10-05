using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public class PurchaseReceiptToleranceService : IPurchaseReceiptToleranceService
{
    private readonly AppDbContext _context;

    public PurchaseReceiptToleranceService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PurchaseReceiptTolerancePolicy?> ResolvePolicyAsync(
        Guid tenantId,
        Guid? branchId,
        Guid? supplierId,
        Guid? categoryId,
        Guid? productId,
        CancellationToken cancellationToken)
    {
        var policies = await _context.PurchaseReceiptTolerancePolicies
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken);

        // Precedence: Product -> Category -> Supplier -> Branch -> Tenant Default
        if (productId.HasValue)
        {
            var match = policies.FirstOrDefault(p => p.ProductId == productId);
            if (match != null) return match;
        }

        if (categoryId.HasValue)
        {
            var match = policies.FirstOrDefault(p => p.CategoryId == categoryId);
            if (match != null) return match;
        }

        if (supplierId.HasValue)
        {
            var match = policies.FirstOrDefault(p => p.SupplierId == supplierId);
            if (match != null) return match;
        }

        if (branchId.HasValue)
        {
            var match = policies.FirstOrDefault(p => p.BranchId == branchId);
            if (match != null) return match;
        }

        return policies.FirstOrDefault(p => !p.ProductId.HasValue && !p.CategoryId.HasValue && !p.SupplierId.HasValue && !p.BranchId.HasValue);
    }

    public async Task EvaluateAndCreateExceptionsAsync(
        Guid receiptId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var receipt = await _context.PurchaseReceipts
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

        if (receipt == null) return;

        // Invalidate active exceptions on changes
        var activeExceptions = await _context.PurchaseReceiptExceptions
            .Where(e => e.PurchaseReceiptId == receiptId && e.Status == "PENDING")
            .ToListAsync(cancellationToken);

        foreach (var ex in activeExceptions)
        {
            ex.Status = "INVALIDATED";
            ex.InvalidatedAt = DateTimeOffset.UtcNow;
            ex.InvalidatedBy = userId;
            ex.InvalidationReason = "Recalculado por alteração quantitativa.";
        }

        foreach (var item in receipt.Items)
        {
            if (!item.PurchaseOrderItemId.HasValue) continue;

            var orderItem = await _context.PurchaseOrderItems
                .FirstOrDefaultAsync(oi => oi.Id == item.PurchaseOrderItemId.Value, cancellationToken);

            if (orderItem == null) continue;

            // Calculate pending
            var pendingQty = orderItem.QuantityOrdered - orderItem.QuantityReceived - orderItem.QuantityCanceled;
            var excess = item.QuantityInStockUnit - pendingQty;

            if (excess > 0)
            {
                var policy = await ResolvePolicyAsync(
                    receipt.TenantId,
                    receipt.BranchId,
                    receipt.PurchaseOrder?.SupplierId,
                    null,
                    item.ProductId,
                    cancellationToken);

                decimal allowedQty = pendingQty;
                if (policy != null)
                {
                    if (policy.ToleranceType == "PERCENTAGE")
                    {
                        allowedQty += pendingQty * (policy.ToleranceValue / 100m);
                    }
                    else
                    {
                        allowedQty += policy.ToleranceValue;
                    }
                }

                if (item.QuantityInStockUnit > allowedQty)
                {
                    var exception = new PurchaseReceiptException
                    {
                        TenantId = receipt.TenantId,
                        PurchaseReceiptId = receiptId,
                        PurchaseReceiptItemId = item.Id,
                        ExceptionType = "OVER_RECEIPT",
                        ExcessQuantity = excess,
                        TolerancePolicyId = policy?.Id,
                        ToleranceTypeSnapshot = policy?.ToleranceType,
                        ToleranceValueSnapshot = policy?.ToleranceValue,
                        AllowedQuantitySnapshot = allowedQty,
                        PendingQuantitySnapshot = pendingQty,
                        PhysicallyReceivedQuantitySnapshot = item.QuantityPhysicallyReceived,
                        ReceiptVersion = receipt.Version,
                        Status = "PENDING",
                        RequestedBy = userId,
                        RequestedAt = DateTimeOffset.UtcNow
                    };
                    _context.PurchaseReceiptExceptions.Add(exception);
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
