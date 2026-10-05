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
    public class PurchaseEfectivationService : IPurchaseEfectivationService
    {
        private readonly AppDbContext _dbContext;

        public PurchaseEfectivationService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task PostReconciliationAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.Items)
                .Include(r => r.FinancialPlan)
                .ThenInclude(p => p!.Installments)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            
            // Idempotency check
            if (rec.Status == "POSTED" && rec.PostingId != null) return; // Idempotent

            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict.");
            if (rec.CostCompositionStatus != "CONFIRMED") throw new InvalidOperationException("Cost Composition must be CONFIRMED.");
            if (rec.FinancialPlan == null || rec.FinancialPlan.Status != "CONFIRMED") throw new InvalidOperationException("Financial Plan must be CONFIRMED.");

            var idempotencyRecord = await _dbContext.IdempotencyRecords
                .FirstOrDefaultAsync(i => i.IdempotencyKey == idempotencyKey && i.TenantId == tenantId, cancellationToken);

            if (idempotencyRecord != null) return; // Already processed idempotently elsewhere

            using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var postingId = Guid.NewGuid();

                // 1. Generate Financial Payables
                foreach (var inst in rec.FinancialPlan.Installments.OrderBy(i => i.Sequence))
                {
                    var payable = new FinancialPayable
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = rec.BranchId,
                        SupplierId = rec.SupplierId,
                        Description = $"Fatura Referente Conferência {rec.Number} (NF {rec.SupplierInvoiceId}) - Parcela {inst.Sequence}/{rec.FinancialPlan.InstallmentCount}",
                        DueDate = DateOnly.FromDateTime(inst.DueDate.Date),
                        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
                        CompetenceDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
                        Amount = inst.Amount,
                        OriginalAmount = inst.Amount,
                        PaidAmount = 0m,
                        Status = "open",
                        Source = "PURCHASE_RECONCILIATION",
                        OriginType = "PurchaseReconciliation",
                        OriginId = rec.Id,
                        PayableNumber = $"REC-{rec.Number}-{inst.Sequence}/{rec.FinancialPlan.InstallmentCount}",
                        InstallmentNumber = inst.Sequence,
                        TotalInstallments = rec.FinancialPlan.InstallmentCount,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.FinancialPayables.Add(payable);
                }

                // 2. Generate Stock Movements
                var defaultWarehouseId = await _dbContext.Warehouses
                    .Where(w => w.TenantId == tenantId && w.BranchId == rec.BranchId)
                    .Select(w => w.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                foreach (var item in rec.Items)
                {
                    if (item.ProductId == null) continue; // Skip non-inventoriable items or unmapped

                    var economicQuantity = item.RecognizedQuantity + item.BonusQuantity;
                    if (economicQuantity <= 0) continue;

                    // Fetch existing stock balance to update average cost safely
                    // Since it's a simplification, we'll just insert movements and let a trigger/worker update balance
                    // In real CQRS, this would emit an event. Here we create StockMovement directly.
                    
                    var movement = new StockMovement
                    {
                        TenantId = tenantId,
                        BranchId = rec.BranchId,
                        WarehouseId = defaultWarehouseId,
                        ProductId = item.ProductId.Value,
                        ProductVariantId = item.ProductVariantId,
                        MovementType = "IN",
                        PhysicalDelta = economicQuantity,
                        PhysicalBefore = 0,
                        PhysicalAfter = economicQuantity,
                        ReferenceType = "PURCHASE_RECONCILIATION",
                        ReferenceId = rec.Id,
                        Reason = "Entrada de Compra",
                        Notes = $"Entrada de Compra - Conferência {rec.Number}",
                        Status = "posted",
                        CreatedAt = DateTimeOffset.UtcNow
                    };

                    _dbContext.StockMovements.Add(movement);
                }

                // 3. Mark Purchase Order Items as fulfilled
                if (rec.PrimaryPurchaseOrderId.HasValue)
                {
                    var poItems = await _dbContext.PurchaseOrderItems
                        .Where(i => i.PurchaseOrderId == rec.PrimaryPurchaseOrderId.Value)
                        .ToListAsync(cancellationToken);

                    foreach (var poItem in poItems)
                    {
                        var recItem = rec.Items.FirstOrDefault(i => i.PrimaryPurchaseOrderItemId == poItem.Id);
                        if (recItem != null)
                        {
                            poItem.QuantityReceived += (recItem.RecognizedQuantity + recItem.BonusQuantity);
                            poItem.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                    }

                    // Check if PO is fully fulfilled
                    if (poItems.All(i => i.QuantityReceived >= i.QuantityOrdered))
                    {
                        var po = await _dbContext.PurchaseOrders.FindAsync(rec.PrimaryPurchaseOrderId.Value);
                        if (po != null)
                        {
                            po.Status = PurchaseOrderStatus.FullyReceived;
                            po.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                    }
                    else if (poItems.Any(i => i.QuantityReceived > 0))
                    {
                        var po = await _dbContext.PurchaseOrders.FindAsync(rec.PrimaryPurchaseOrderId.Value);
                        if (po != null)
                        {
                            po.Status = PurchaseOrderStatus.PartiallyReceived;
                            po.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                    }
                }

                // Update reconciliation
                rec.Status = "POSTED";
                rec.PostedAt = DateTimeOffset.UtcNow;
                rec.PostedBy = userId;
                rec.PostingId = postingId;
                rec.Version++;
                rec.UpdatedAt = DateTimeOffset.UtcNow;

                _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseReconciliationId = rec.Id,
                    Action = "POSTED_TO_FINANCE_AND_STOCK",
                    Version = rec.Version,
                    PerformedAt = DateTimeOffset.UtcNow,
                    PerformedBy = userId
                });

                var idempotency = new IdempotencyRecord
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = rec.BranchId,
                    UserId = userId,
                    IdempotencyKey = idempotencyKey,
                    CompletedAt = DateTimeOffset.UtcNow,
                    Route = "PurchaseEfectivation",
                    RequestHash = reconciliationId.ToString(),
                    Status = "completed",
                    ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
                    LockedUntil = DateTimeOffset.UtcNow
                };
                _dbContext.IdempotencyRecords.Add(idempotency);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task ReverseReconciliationAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            string reason,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.Items)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict.");
            if (rec.Status != "POSTED") throw new InvalidOperationException("Only POSTED reconciliations can be reversed.");

            using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                // 1. Reverse Financial Payables
                var payables = await _dbContext.FinancialPayables
                    .Where(p => p.Source == "PURCHASE_RECONCILIATION" && p.TenantId == tenantId)
                    .ToListAsync(cancellationToken);

                foreach (var payable in payables)
                {
                    if (payable.Status == "paid" || payable.Status == "partially_paid")
                        throw new InvalidOperationException($"Cannot reverse: Payable {payable.Description} has already been paid.");

                    payable.Status = "canceled";
                    payable.UpdatedAt = DateTimeOffset.UtcNow;
                }

                // 2. Reverse Stock Movements
                var movements = await _dbContext.StockMovements
                    .Where(m => m.ReferenceType == "PURCHASE_RECONCILIATION" && m.ReferenceId == rec.Id && m.TenantId == tenantId)
                    .ToListAsync(cancellationToken);

                foreach (var m in movements)
                {
                    var reverseMovement = new StockMovement
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = m.BranchId,
                        WarehouseId = m.WarehouseId,
                        ProductId = m.ProductId,
                        ProductVariantId = m.ProductVariantId,
                        MovementType = "OUT",
                        PhysicalDelta = m.PhysicalDelta,
                        PhysicalBefore = m.PhysicalAfter,
                        PhysicalAfter = m.PhysicalBefore,
                        ReferenceType = "RECONCILIATION_REVERSAL",
                        ReferenceId = rec.Id,
                        Reason = "Estorno de Entrada",
                        Notes = $"Estorno de Entrada - Conferência {rec.Number}: {reason}",
                        Status = "posted",
                        CreatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.StockMovements.Add(reverseMovement);
                }

                // 3. Reverse PO Items
                if (rec.PrimaryPurchaseOrderId.HasValue)
                {
                    var poItems = await _dbContext.PurchaseOrderItems
                        .Where(i => i.PurchaseOrderId == rec.PrimaryPurchaseOrderId.Value)
                        .ToListAsync(cancellationToken);

                    foreach (var poItem in poItems)
                    {
                        var recItem = rec.Items.FirstOrDefault(i => i.PrimaryPurchaseOrderItemId == poItem.Id);
                        if (recItem != null)
                        {
                            poItem.QuantityReceived -= (recItem.RecognizedQuantity + recItem.BonusQuantity);
                            if (poItem.QuantityReceived < 0) poItem.QuantityReceived = 0;
                            poItem.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                    }

                    var po = await _dbContext.PurchaseOrders.FindAsync(rec.PrimaryPurchaseOrderId.Value);
                    if (po != null)
                    {
                        po.Status = poItems.Any(i => i.QuantityReceived > 0) ? PurchaseOrderStatus.PartiallyReceived : PurchaseOrderStatus.Approved;
                        po.UpdatedAt = DateTimeOffset.UtcNow;
                    }
                }

                // Update reconciliation
                rec.Status = "REVERSED";
                rec.ReversedAt = DateTimeOffset.UtcNow;
                rec.ReversedBy = userId;
                rec.ReversalReason = reason;
                rec.Version++;
                rec.UpdatedAt = DateTimeOffset.UtcNow;

                var history = new PurchaseReconciliationHistory
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseReconciliationId = reconciliationId,
                    FromStatus = "POSTED",
                    ToStatus = "REVERSED",
                    Action = "REVERSE",
                    Reason = reason,
                    PerformedBy = userId,
                    PerformedAt = DateTimeOffset.UtcNow,
                    MetadataJson = "{}"
                };
                _dbContext.PurchaseReconciliationHistory.Add(history);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
