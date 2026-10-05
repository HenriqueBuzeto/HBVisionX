using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using OticaSaas.Application.Services.Purchases.Models;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public class PurchaseReconciliationService : IPurchaseReconciliationService
    {
        private readonly AppDbContext _dbContext;
        private readonly IPurchaseReconciliationDivergenceEngine _divergenceEngine;
        private readonly IPurchaseCostApportionmentEngine _costApportionmentEngine;
        private readonly ILogger<PurchaseReconciliationService> _logger;

        public PurchaseReconciliationService(
            AppDbContext dbContext,
            IPurchaseReconciliationDivergenceEngine divergenceEngine,
            IPurchaseCostApportionmentEngine costApportionmentEngine,
            ILogger<PurchaseReconciliationService> logger)
        {
            _dbContext = dbContext;
            _divergenceEngine = divergenceEngine;
            _costApportionmentEngine = costApportionmentEngine;
            _logger = logger;
        }

        public async Task<GetOrCreateReconciliationResult> GetOrCreateFromPreparedReceiptAsync(
            Guid tenantId,
            Guid branchId,
            Guid supplierInvoiceId,
            Guid purchaseReceiptId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            // 1. Cross-validate input entities
            var invoice = await _dbContext.SupplierInvoices
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Id == supplierInvoiceId && x.TenantId == tenantId, cancellationToken);

            if (invoice == null)
                throw new InvalidOperationException("Invoice not found.");
            
            if (invoice.BranchId != branchId)
                throw new InvalidOperationException("Invoice BranchId mismatch.");

            var receipt = await _dbContext.PurchaseReceipts
                .FirstOrDefaultAsync(x => x.Id == purchaseReceiptId && x.TenantId == tenantId, cancellationToken);

            if (receipt == null)
                throw new InvalidOperationException("Receipt not found.");

            if (receipt.BranchId != branchId)
                throw new InvalidOperationException("Receipt BranchId mismatch.");

            if (receipt.SourceType != "SUPPLIER_INVOICE")
                throw new InvalidOperationException("Receipt SourceType must be SUPPLIER_INVOICE.");

            if (receipt.SupplierInvoiceId != supplierInvoiceId)
                throw new InvalidOperationException("Receipt SupplierInvoiceId mismatch.");

            // 2. Fetch active reconciliation by cycle
            int activeCycle = 1; // Simplification, could be retrieved from a config or highest cycle
            var existing = await _dbContext.PurchaseReconciliations
                .Where(x => x.TenantId == tenantId && 
                            x.SupplierInvoiceId == supplierInvoiceId &&
                            x.ReconciliationCycle == activeCycle)
                .FirstOrDefaultAsync(cancellationToken);

            if (existing != null)
            {
                if (existing.Status == "POSTED" || existing.Status == "REVERSED" || existing.Status == "CANCELED")
                    throw new InvalidOperationException($"Cannot attach receipt to a reconciliation in {existing.Status} status.");

                // Validate receipt is not linked elsewhere incompatibly
                var existingLink = await _dbContext.PurchaseReconciliationReceipts
                    .FirstOrDefaultAsync(x => x.PurchaseReceiptId == purchaseReceiptId && x.TenantId == tenantId, cancellationToken);
                
                if (existingLink != null && existingLink.PurchaseReconciliationId != existing.Id)
                    throw new InvalidOperationException("Receipt already linked to another reconciliation.");

                bool receiptLinked = await AttachReceiptInternalAsync(tenantId, existing, purchaseReceiptId, existing.Version, cancellationToken);
                
                return new GetOrCreateReconciliationResult(
                    ReconciliationId: existing.Id,
                    Number: existing.Number,
                    Status: existing.Status,
                    Version: existing.Version,
                    WasCreated: false,
                    WasReceiptLinked: receiptLinked
                );
            }

            // 3. Create idempotently and atomically
            using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var reconciliation = new PurchaseReconciliation
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchId,
                    SupplierInvoiceId = supplierInvoiceId,
                    SupplierId = invoice.SupplierId.GetValueOrDefault(),
                    PrimaryPurchaseOrderId = invoice.PurchaseOrderId,
                    CreationIdempotencyKey = idempotencyKey,
                    Status = "PENDING_PHYSICAL_RECEIPT",
                    ReconciliationCycle = activeCycle,
                    Number = $"REC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0,4).ToUpper()}",
                    Version = 1,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                _dbContext.PurchaseReconciliations.Add(reconciliation);

                // Fetch Order Items to map original ordered quantities
                var orderItems = invoice.PurchaseOrderId.HasValue 
                    ? await _dbContext.PurchaseOrderItems.Where(x => x.PurchaseOrderId == invoice.PurchaseOrderId).ToDictionaryAsync(x => x.Id, cancellationToken)
                    : new System.Collections.Generic.Dictionary<Guid, PurchaseOrderItem>();

                foreach (var invItem in invoice.Items)
                {
                    decimal orderedQty = 0;
                    decimal orderedPrice = 0;

                    if (invItem.PurchaseOrderItemId.HasValue && orderItems.TryGetValue(invItem.PurchaseOrderItemId.Value, out var orderItem))
                    {
                        orderedQty = orderItem.QuantityOrdered;
                        orderedPrice = orderItem.UnitCost;
                    }

                    var recItem = new PurchaseReconciliationItem
                    {
                        Id = Guid.NewGuid(),
                        PurchaseReconciliationId = reconciliation.Id,
                        TenantId = tenantId,
                        SupplierInvoiceItemId = invItem.Id,
                        ProductId = invItem.ProductId,
                        ProductVariantId = invItem.ProductVariantId,
                        PrimaryPurchaseOrderItemId = invItem.PurchaseOrderItemId,
                        InvoicedQuantity = invItem.CommercialQuantity,
                        OrderedQuantity = orderedQty,
                        ReceivedQuantity = 0,
                        AcceptedQuantity = 0,
                        QuarantineQuantity = 0,
                        RejectedQuantity = 0,
                        InvoicedUnitPrice = invItem.CommercialUnitValue,
                        OrderedUnitPrice = orderedPrice,
                        ConversionFactorSnapshot = invItem.ConversionFactorSnapshot == 0 ? 1m : invItem.ConversionFactorSnapshot,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.PurchaseReconciliationItems.Add(recItem);
                }

                await AttachReceiptInternalAsync(tenantId, reconciliation, purchaseReceiptId, reconciliation.Version, cancellationToken);
                
                // History
                _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
                {
                    Id = Guid.NewGuid(),
                    PurchaseReconciliationId = reconciliation.Id,
                    TenantId = tenantId,
                    Action = "RECONCILIATION_CREATED",
                    Version = 1,
                    PerformedAt = DateTimeOffset.UtcNow
                });

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new GetOrCreateReconciliationResult(
                    ReconciliationId: reconciliation.Id,
                    Number: reconciliation.Number,
                    Status: reconciliation.Status,
                    Version: reconciliation.Version,
                    WasCreated: true,
                    WasReceiptLinked: true
                );
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx && 
                                               pgEx.SqlState == "23505" && 
                                               pgEx.ConstraintName == "IX_purchase_reconciliations_tenant_id_supplier_invoice_id_reco~")
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();

                _logger.LogWarning(ex, "Unique constraint violation on reconciliation creation (23505). Retrieving winner.");
                
                var winner = await _dbContext.PurchaseReconciliations
                    .FirstOrDefaultAsync(x => x.TenantId == tenantId && 
                                              x.SupplierInvoiceId == supplierInvoiceId &&
                                              x.ReconciliationCycle == activeCycle, cancellationToken);
                
                if (winner == null) throw new InvalidOperationException("Failed to retrieve reconciliation winner after 23505.");

                bool receiptLinked = await AttachReceiptInternalAsync(tenantId, winner, purchaseReceiptId, winner.Version, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return new GetOrCreateReconciliationResult(
                    ReconciliationId: winner.Id,
                    Number: winner.Number,
                    Status: winner.Status,
                    Version: winner.Version,
                    WasCreated: false,
                    WasReceiptLinked: receiptLinked
                );
            }
        }

        public async Task AttachReceiptAsync(
            Guid tenantId,
            Guid reconciliationId,
            Guid purchaseReceiptId,
            long expectedVersion,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);
            
            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");

            bool linked = await AttachReceiptInternalAsync(tenantId, rec, purchaseReceiptId, expectedVersion, cancellationToken);
            
            if (linked)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        private async Task<bool> AttachReceiptInternalAsync(
            Guid tenantId,
            PurchaseReconciliation reconciliation,
            Guid purchaseReceiptId,
            long expectedVersion,
            CancellationToken cancellationToken)
        {
            var exists = await _dbContext.PurchaseReconciliationReceipts
                .AnyAsync(x => x.PurchaseReconciliationId == reconciliation.Id && x.PurchaseReceiptId == purchaseReceiptId, cancellationToken);

            if (exists) return false;

            if (reconciliation.Version != expectedVersion) 
                throw new InvalidOperationException("Concurrency conflict");

            var receiptLink = new PurchaseReconciliationReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = reconciliation.BranchId,
                PurchaseReconciliationId = reconciliation.Id,
                PurchaseReceiptId = purchaseReceiptId,
                IsActive = true,
                LinkedAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.PurchaseReconciliationReceipts.Add(receiptLink);
            
            reconciliation.Version++;
            reconciliation.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = reconciliation.Id,
                TenantId = tenantId,
                Action = "RECEIPT_LINKED",
                Version = reconciliation.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            return true;
        }

        public async Task RefreshPhysicalSnapshotAsync(
            Guid tenantId,
            Guid reconciliationId,
            Guid purchaseReceiptId,
            long expectedVersion,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Items)
                .Include(x => x.Receipts)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");

            var linkedReceiptIds = rec.Receipts.Where(r => r.IsActive).Select(r => r.PurchaseReceiptId).ToList();

            var allReceiptItems = await _dbContext.PurchaseReceiptItems
                .Include(x => x.Dispositions)
                .Where(x => x.TenantId == tenantId && linkedReceiptIds.Contains(x.PurchaseReceiptId))
                .ToListAsync(cancellationToken);

            foreach (var item in rec.Items)
            {
                var matchedReceiptItems = allReceiptItems
                    .Where(x => x.ProductId == item.ProductId && x.ProductVariantId == item.ProductVariantId)
                    .ToList();

                item.ReceivedQuantity = matchedReceiptItems.Sum(x => x.QuantityPhysicallyReceived);
                
                var dispositions = matchedReceiptItems.SelectMany(x => x.Dispositions).ToList();
                item.AcceptedQuantity = dispositions.Where(d => d.DispositionType == "ACCEPTED").Sum(d => d.Quantity);
                item.QuarantineQuantity = dispositions.Where(d => d.DispositionType == "QUARANTINED").Sum(d => d.Quantity);
                item.RejectedQuantity = dispositions.Where(d => d.DispositionType == "REFUSED_AT_DOCK").Sum(d => d.Quantity);
                
                item.UpdatedAt = DateTimeOffset.UtcNow;
            }

            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;
            
            if (rec.CostCompositionStatus == "CALCULATED")
            {
                rec.CostCompositionStatus = "INVALIDATED";
                rec.CostCompositionVersion++;
            }

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "PHYSICAL_SNAPSHOT_REFRESHED",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task RecalculateDivergencesAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Items)
                .Include(x => x.Divergences)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");

            var snapshotItems = rec.Items.Select(x => new PurchaseReconciliationItemSnapshot(
                x.Id,
                x.PrimaryPurchaseOrderItemId,
                x.SupplierInvoiceItemId.GetValueOrDefault(),
                x.ProductId,
                x.ProductVariantId,
                x.StockUnitSnapshot ?? "UN",
                x.CommercialUnitSnapshot ?? "UN",
                x.StockUnitSnapshot ?? "UN",
                x.ConversionFactorSnapshot,
                x.OrderedQuantity,
                x.InvoicedQuantity,
                x.ReceivedQuantity,
                x.AcceptedQuantity,
                x.QuarantineQuantity,
                x.RejectedQuantity,
                x.OrderedUnitPrice,
                x.InvoicedUnitPrice,
                x.RecognizedUnitPrice
            )).ToList();

            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);

            var snapshot = new PurchaseReconciliationSnapshot(
                rec.Id,
                rec.Version,
                tenantId,
                rec.BranchId,
                rec.SupplierInvoiceId,
                snapshotItems,
                tolerances
            );

            var engineResult = _divergenceEngine.Detect(snapshot);

            foreach (var div in rec.Divergences.Where(d => d.IsActive))
            {
                div.Status = "INVALIDATED";
                div.IsActive = false;
                div.InvalidatedAt = DateTimeOffset.UtcNow;
                div.InvalidationReason = "RECALCULATED";
                div.UpdatedAt = DateTimeOffset.UtcNow;
            }

            foreach (var divResult in engineResult.Divergences)
            {
                var div = new PurchaseReconciliationDivergence
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseReconciliationId = rec.Id,
                    PurchaseReconciliationItemId = divResult.ReconciliationItemId,
                    Code = divResult.Code,
                    Category = divResult.Category,
                    Severity = divResult.Severity,
                    ExpectedValue = divResult.ExpectedValue,
                    ActualValue = divResult.ActualValue,
                    AbsoluteDifference = divResult.AbsoluteDifference,
                    PercentageDifference = divResult.PercentageDifference,
                    BlocksApproval = divResult.BlocksApproval,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    SourceVersion = rec.Version,
                    EngineVersion = engineResult.SourceVersion
                };
                _dbContext.PurchaseReconciliationDivergences.Add(div);
                rec.Divergences.Add(div);
            }

            bool hasCritical = rec.Divergences.Any(d => d.IsActive && d.Status == "OPEN" && d.Severity == "CRITICAL");
            
            // Determinar Status
            var linkedReceiptIdsForStatus = rec.Receipts.Where(r => r.IsActive).Select(r => r.PurchaseReceiptId).ToList();
            var incompleteStatuses = new[] { PurchaseReceiptStatus.Draft, PurchaseReceiptStatus.InConference, PurchaseReceiptStatus.AwaitingManualApproval, PurchaseReceiptStatus.AwaitingOverReceiptApproval };
            var hasIncompleteReceipts = await _dbContext.PurchaseReceipts
                .AnyAsync(r => r.TenantId == tenantId && linkedReceiptIdsForStatus.Contains(r.Id) && incompleteStatuses.Contains(r.Status), cancellationToken);
            
            if (hasCritical)
            {
                rec.Status = "DIVERGENT";
            }
            else if (hasIncompleteReceipts)
            {
                rec.Status = "PENDING_PHYSICAL_RECEIPT";
            }
            else
            {
                rec.Status = "PENDING_COMMERCIAL_REVIEW";
            }

            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "DIVERGENCES_RECALCULATED",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<ResolveDivergenceResult> ResolveDivergenceAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            Guid divergenceId,
            long expectedVersion,
            string resolutionType,
            string reason,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Divergences)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId && x.BranchId == branchId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");
            if (rec.Status == "POSTED" || rec.Status == "CANCELED" || rec.Status == "REVERSED")
                throw new InvalidOperationException("Cannot resolve divergence in a terminal status.");
            if (string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Reason is required.");

            var div = rec.Divergences.FirstOrDefault(d => d.Id == divergenceId);
            if (div == null) throw new InvalidOperationException("Divergence not found.");
            
            if (div.Status == "RESOLVED")
            {
                // Idempotency check could go here if we stored idempotencyKey on divergence
                return new ResolveDivergenceResult(true, "Already resolved", rec.Version);
            }

            if (!div.IsActive || div.Status != "OPEN")
                throw new InvalidOperationException("Divergence is not OPEN and ACTIVE.");

            div.Status = "RESOLVED";
            div.ResolutionType = resolutionType;
            div.ResolutionReason = reason;
            div.ResolvedAt = DateTimeOffset.UtcNow;
            div.ResolvedBy = userId;
            div.UpdatedAt = DateTimeOffset.UtcNow;

            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;
            
            if (rec.CostCompositionStatus == "CALCULATED")
            {
                rec.CostCompositionStatus = "INVALIDATED";
                rec.CostCompositionVersion++;
            }

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "DIVERGENCE_RESOLVED",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            return new ResolveDivergenceResult(true, "Divergence resolved", rec.Version);
        }

        public async Task<OverrideDivergenceResult> OverrideDivergenceAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            Guid divergenceId,
            long expectedVersion,
            string Reason,
            string justification,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Divergences)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId && x.BranchId == branchId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");
            if (rec.Status == "POSTED" || rec.Status == "CANCELED" || rec.Status == "REVERSED")
                throw new InvalidOperationException("Cannot override divergence in a terminal status.");
            if (string.IsNullOrWhiteSpace(justification)) throw new InvalidOperationException("Justification is required.");

            var div = rec.Divergences.FirstOrDefault(d => d.Id == divergenceId);
            if (div == null) throw new InvalidOperationException("Divergence not found.");

            if (div.Status == "OVERRIDDEN") return new OverrideDivergenceResult(true, "Already overridden", rec.Version);
            if (!div.IsActive || div.Status != "OPEN") throw new InvalidOperationException("Divergence is not OPEN and ACTIVE.");

            if (div.Category == "STRUCTURAL_ERROR") throw new InvalidOperationException("Cannot override a structural error.");

            div.Status = "OVERRIDDEN";
            div.WasOverride = true;
            div.ResolutionType = "OVERRIDE";
            div.ResolutionReason = $"{Reason}: {justification}";
            div.ResolvedAt = DateTimeOffset.UtcNow;
            div.ResolvedBy = userId;
            div.UpdatedAt = DateTimeOffset.UtcNow;

            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;
            
            if (rec.CostCompositionStatus == "CALCULATED")
            {
                rec.CostCompositionStatus = "INVALIDATED";
                rec.CostCompositionVersion++;
            }

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "DIVERGENCE_OVERRIDDEN",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            return new OverrideDivergenceResult(true, "Divergence overridden", rec.Version);
        }

        public async Task<SubmitForApprovalResult> SubmitForApprovalAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            long expectedVersion,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Divergences)
                .Include(x => x.Receipts)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId && x.BranchId == branchId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");
            
            if (rec.Status == "PENDING_APPROVAL" || rec.Status == "READY_TO_POST") 
                return new SubmitForApprovalResult(true, "Already submitted", rec.Version, rec.Status);

            var linkedReceiptIds = rec.Receipts.Where(r => r.IsActive).Select(r => r.PurchaseReceiptId).ToList();
            var incompleteStatuses = new[] { PurchaseReceiptStatus.Draft, PurchaseReceiptStatus.InConference, PurchaseReceiptStatus.AwaitingManualApproval, PurchaseReceiptStatus.AwaitingOverReceiptApproval };
            var hasIncompleteReceipts = await _dbContext.PurchaseReceipts
                .AnyAsync(r => r.TenantId == tenantId && linkedReceiptIds.Contains(r.Id) && incompleteStatuses.Contains(r.Status), cancellationToken);

            if (hasIncompleteReceipts)
                throw new InvalidOperationException("Cannot submit. There are incomplete physical receipts.");

            var hasCriticalOpen = rec.Divergences.Any(d => d.IsActive && d.Status == "OPEN" && d.BlocksApproval);
            if (hasCriticalOpen)
                throw new InvalidOperationException("Cannot submit. There are blocking divergences open.");

            rec.Status = "PENDING_APPROVAL"; // Or READY_TO_POST depending on config, but PENDING_APPROVAL is safe default
            
            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "SUBMITTED_FOR_APPROVAL",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            return new SubmitForApprovalResult(true, "Submitted for approval", rec.Version, rec.Status);
        }

        public async Task ApplyCostAllocationAsync(
            Guid tenantId,
            Guid reconciliationId,
            string costType,
            string allocationMethod,
            decimal sourceAmount,
            long expectedVersion,
            System.Collections.Generic.List<Features.Purchases.Reconciliations.Commands.ManualAllocationDto>? manualAllocations,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Items)
                .Include(x => x.CostAllocations)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");
            if (rec.Status != "PENDING_COMMERCIAL_REVIEW" && rec.Status != "DIVERGENT")
                throw new InvalidOperationException($"Cannot change cost allocation in current status: {rec.Status}. Only allowed in PENDING_COMMERCIAL_REVIEW or DIVERGENT.");

            // Invalidate old allocations of the same type
            var oldAllocations = rec.CostAllocations.Where(a => a.CostType == costType && a.Status == "ACTIVE").ToList();
            foreach (var old in oldAllocations)
            {
                old.Status = "INVALIDATED";
                old.InvalidatedAt = DateTimeOffset.UtcNow;
                old.InvalidationReason = "REPLACED";
                old.SupersededByVersion = rec.CostCompositionVersion + 1;
            }

            // Map request to engine
            var engineRequestItems = rec.Items.Select(item => new ApportionmentItemRequest(
                ReconciliationItemId: item.Id,
                RecognizedQuantity: item.RecognizedQuantity,
                RecognizedItemValue: item.RecognizedQuantity * item.RecognizedUnitPrice,
                TotalWeightSnapshot: item.TotalWeightSnapshot,
                ManualAmount: allocationMethod == "MANUAL" ? manualAllocations?.FirstOrDefault(m => m.ReconciliationItemId == item.Id)?.Amount : null,
                BonusQuantity: item.BonusQuantity
            )).ToList();

            var engineRequest = new CostApportionmentRequest(
                CostType: costType,
                AllocationMethod: allocationMethod,
                SourceAmount: sourceAmount,
                Precision: 6,
                Items: engineRequestItems
            );

            // Run Engine
            var result = _costApportionmentEngine.Calculate(engineRequest);

            // Apply new allocations
            foreach (var alloc in result.Allocations)
            {
                var newAllocation = new PurchaseCostAllocation
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseReconciliationId = rec.Id,
                    PurchaseReconciliationItemId = alloc.ReconciliationItemId,
                    CostType = costType,
                    AllocationMethod = allocationMethod,
                    SourceAmount = sourceAmount,
                    AllocationBasisValue = alloc.AllocationBasisValue,
                    CalculatedRawAmount = alloc.CalculatedRawAmount,
                    AllocatedAmount = alloc.AllocatedAmount,
                    FractionalRemainder = alloc.FractionalRemainder,
                    IsResidualAdjustment = alloc.IsResidualAdjustment,
                    ManualAmount = engineRequestItems.First(i => i.ReconciliationItemId == alloc.ReconciliationItemId).ManualAmount,
                    Version = rec.CostCompositionVersion + 1,
                    CostCompositionVersion = rec.CostCompositionVersion + 1,
                    Status = "ACTIVE",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = rec.CreatedBy // Simplification
                };
                // Explicitly add to context to prevent EF from incorrectly assuming it is an update
                _dbContext.Add(newAllocation);
                rec.CostAllocations.Add(newAllocation);
            }

            rec.CostCompositionStatus = "CALCULATED";
            rec.CostCompositionVersion++;
            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;
            
            // Note: RecalculateCostCompositionAsync must be called after to update item totals
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task RecalculateCostCompositionAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(x => x.Items)
                .Include(x => x.CostAllocations)
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict");
            if (rec.Status != "PENDING_COMMERCIAL_REVIEW" && rec.Status != "DIVERGENT")
                throw new InvalidOperationException($"Cannot recalculate cost composition in current status: {rec.Status}.");

            var activeAllocations = rec.CostAllocations.Where(a => a.Status == "ACTIVE").ToList();

            // Reset totals
            rec.RecognizedFreightAmount = 0;
            rec.RecognizedInsuranceAmount = 0;
            rec.RecognizedOtherExpensesAmount = 0;
            rec.RecognizedDiscountAmount = 0;
            rec.RecognizedBonusAmount = 0;

            foreach (var alloc in activeAllocations)
            {
                if (alloc.CostType == "FREIGHT" && alloc.PurchaseReconciliationItemId == null) rec.RecognizedFreightAmount += alloc.SourceAmount;
                if (alloc.CostType == "INSURANCE" && alloc.PurchaseReconciliationItemId == null) rec.RecognizedInsuranceAmount += alloc.SourceAmount;
                if (alloc.CostType == "OTHER_EXPENSE" && alloc.PurchaseReconciliationItemId == null) rec.RecognizedOtherExpensesAmount += alloc.SourceAmount;
                if (alloc.CostType == "GLOBAL_DISCOUNT" && alloc.PurchaseReconciliationItemId == null) rec.RecognizedDiscountAmount += alloc.SourceAmount;
                if (alloc.CostType == "GLOBAL_BONUS" && alloc.PurchaseReconciliationItemId == null) rec.RecognizedBonusAmount += alloc.SourceAmount;
            }
            
            // To be precise, the engine sets SourceAmount on the request. We should really sum distinct source amounts per cost type.
            var distinctCosts = activeAllocations.GroupBy(a => a.CostType).Select(g => new { CostType = g.Key, SourceAmount = g.First().SourceAmount }).ToList();
            rec.RecognizedFreightAmount = distinctCosts.Where(c => c.CostType == "FREIGHT").Sum(c => c.SourceAmount);
            rec.RecognizedInsuranceAmount = distinctCosts.Where(c => c.CostType == "INSURANCE").Sum(c => c.SourceAmount);
            rec.RecognizedOtherExpensesAmount = distinctCosts.Where(c => c.CostType == "OTHER_EXPENSE").Sum(c => c.SourceAmount);
            rec.RecognizedDiscountAmount = distinctCosts.Where(c => c.CostType == "GLOBAL_DISCOUNT").Sum(c => c.SourceAmount);
            rec.RecognizedBonusAmount = distinctCosts.Where(c => c.CostType == "GLOBAL_BONUS").Sum(c => c.SourceAmount);

            decimal finalAcquisitionCost = 0;

            foreach (var item in rec.Items)
            {
                var itemAllocs = activeAllocations.Where(a => a.PurchaseReconciliationItemId == item.Id).ToList();
                
                item.BaseItemAmount = item.RecognizedQuantity * item.RecognizedUnitPrice;
                item.AllocatedFreight = itemAllocs.Where(a => a.CostType == "FREIGHT").Sum(a => a.AllocatedAmount);
                item.AllocatedInsurance = itemAllocs.Where(a => a.CostType == "INSURANCE").Sum(a => a.AllocatedAmount);
                item.AllocatedOtherExpenses = itemAllocs.Where(a => a.CostType == "OTHER_EXPENSE").Sum(a => a.AllocatedAmount);
                item.AllocatedGlobalDiscount = itemAllocs.Where(a => a.CostType == "GLOBAL_DISCOUNT").Sum(a => a.AllocatedAmount);
                item.AllocatedBonus = itemAllocs.Where(a => a.CostType == "GLOBAL_BONUS").Sum(a => a.AllocatedAmount);

                item.FinalItemAcquisitionCost = item.BaseItemAmount 
                                              + item.AllocatedFreight 
                                              + item.AllocatedInsurance 
                                              + item.AllocatedOtherExpenses 
                                              - item.AllocatedGlobalDiscount 
                                              - item.AllocatedBonus;

                var economicQuantity = item.RecognizedQuantity + item.BonusQuantity;
                item.FinalUnitCost = economicQuantity > 0 
                                     ? item.FinalItemAcquisitionCost / economicQuantity 
                                     : 0;

                item.CostSnapshotVersion = rec.CostCompositionVersion;
                finalAcquisitionCost += item.FinalItemAcquisitionCost;
            }

            rec.TotalRecognizedAmount = rec.Items.Sum(i => i.BaseItemAmount);
            rec.FinalAcquisitionCost = finalAcquisitionCost;
            
            // Build deterministic Hash
            var hashBuilder = new System.Text.StringBuilder();
            hashBuilder.Append($"REC_{rec.Id}_V{rec.Version}_CV{rec.CostCompositionVersion}_");
            foreach (var item in rec.Items.OrderBy(i => i.Id))
            {
                hashBuilder.Append($"I{item.Id}_RQ{item.RecognizedQuantity}_BQ{item.BonusQuantity}_RU{item.RecognizedUnitPrice}_W{item.TotalWeightSnapshot}_");
            }
            foreach (var alloc in activeAllocations.OrderBy(a => a.CostType).ThenBy(a => a.AllocationMethod).ThenBy(a => a.PurchaseReconciliationItemId))
            {
                hashBuilder.Append($"A_{alloc.CostType}_{alloc.AllocationMethod}_{alloc.SourceAmount}_{alloc.AllocatedAmount}_");
            }
            
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(hashBuilder.ToString()));
                rec.CostCompositionHash = Convert.ToBase64String(hashBytes);
            }

            rec.CostCompositionStatus = "CALCULATED";
            rec.CostCalculatedAt = DateTimeOffset.UtcNow;
            
            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task ConfirmCostCompositionAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            string costCompositionHash,
            string idempotencyKey,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .FirstOrDefaultAsync(x => x.Id == reconciliationId && x.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            
            // Idempotency check
            if (rec.CostCompositionStatus == "CONFIRMED" && rec.CostCompositionHash == costCompositionHash)
                return; // Idempotent replay

            if (rec.Version != expectedVersion) throw new InvalidOperationException("Concurrency conflict on reconciliation version.");
            
            if (rec.CostCompositionStatus != "CALCULATED")
                throw new InvalidOperationException($"Cannot confirm cost composition in status: {rec.CostCompositionStatus}. Must be CALCULATED.");

            if (rec.CostCompositionHash != costCompositionHash)
                throw new InvalidOperationException("STALE_COST_COMPOSITION: The base data has changed and the hash does not match. Please recalculate.");

            // Validations that prevent confirmation
            var hasMissingWeight = await _dbContext.PurchaseCostAllocations
                .AnyAsync(a => a.PurchaseReconciliationId == reconciliationId && a.Status == "ACTIVE" && a.AllocationMethod == "BY_WEIGHT" && a.AllocationBasisValue <= 0, cancellationToken);
            
            if (hasMissingWeight)
                throw new InvalidOperationException("Cannot confirm: BY_WEIGHT method is used but one or more items lack a valid weight.");

            // Update status
            rec.CostCompositionStatus = "CONFIRMED";
            rec.Version++;
            rec.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.PurchaseReconciliationHistory.Add(new PurchaseReconciliationHistory
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = rec.Id,
                TenantId = tenantId,
                Action = "COST_COMPOSITION_CONFIRMED",
                Version = rec.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
