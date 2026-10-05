using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Application.DataMigrations.Sales.Hash;
using OticaSaas.Application.DataMigrations.Sales.Resolution;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Sales.Promotion;

public sealed class SalesPromotionService : ISalesPromotionService
{
    private readonly AppDbContext _dbContext;
    private readonly ISalesReplacementPolicy _replacementPolicy;
    private readonly ISalesBusinessHashCalculator _hashCalculator;
    private readonly ISalesReferenceResolver _referenceResolver;

    public SalesPromotionService(
        AppDbContext dbContext,
        ISalesReplacementPolicy replacementPolicy,
        ISalesBusinessHashCalculator hashCalculator,
        ISalesReferenceResolver referenceResolver)
    {
        _dbContext = dbContext;
        _replacementPolicy = replacementPolicy;
        _hashCalculator = hashCalculator;
        _referenceResolver = referenceResolver;
    }

    public async Task<PromotionStats> PromoteSalesAsync(
        List<CanonicalSaleAggregate> aggregates,
        string tenantId,
        string branchId,
        Guid jobId,
        Guid userId,
        string approvedBlueprintHash,
        string salesPromotionPlanHash,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);
        var branchGuid = Guid.Parse(branchId);
        int total = 0;
        int skipped = 0;
        int inserted = 0;
        int updated = 0;
        int failed = 0;
        var logs = new List<string>();

        logs.Add($"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}] Iniciando promoção física do lote de Vendas...");

        foreach (var aggregate in aggregates)
        {
            total++;
            logs.Add($"\n--- Promovendo Venda ID Legada: {aggregate.Sale.SourcePrimaryKey} ---");

            try
            {
                var currentBusinessHash = _hashCalculator.CalculateBusinessHash(aggregate);

                // 1. Evaluate replacement policy
                var decision = await _replacementPolicy.EvaluateReplacementAsync(
                    aggregate, tenantId, branchId, currentBusinessHash, cancellationToken
                );

                if (decision.Action == "Skip")
                {
                    skipped++;
                    logs.Add($"[Skip] Venda pulada: {decision.Reason}");
                    continue;
                }
                else if (decision.Action == "Conflict")
                {
                    failed++;
                    logs.Add($"[Conflict] Erro na promoção: {decision.Reason}");
                    continue;
                }

                // 2. Resolve references
                var refs = await _referenceResolver.ResolveReferencesAsync(aggregate, tenantId, cancellationToken);
                var itemRefs = new List<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)>();
                foreach (var item in aggregate.Items)
                {
                    var resolvedItem = await _referenceResolver.ResolveItemReferencesAsync(item, tenantId, cancellationToken);
                    itemRefs.Add(resolvedItem);
                }

                // Assert resolved references
                if (!refs.CustomerResolved || !refs.BranchResolved || !refs.SellerResolved || itemRefs.Any(i => !i.ProductResolved || (i.VariantId == null && i.VariantResolved == false)))
                {
                    failed++;
                    logs.Add($"[Failed] Referências obrigatórias não resolvidas para o agregado.");
                    continue;
                }

                // 3. Atomicity: Database transaction per sale
                using (var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken))
                {
                    // Create new target Sale
                    var targetSaleId = Guid.NewGuid();
                    var targetSale = new Sale
                    {
                        Id = targetSaleId,
                        TenantId = tenantGuid,
                        BranchId = refs.ResolvedBranchId != null ? Guid.Parse(refs.ResolvedBranchId) : branchGuid,
                        CustomerId = refs.ResolvedCustomerId != null ? Guid.Parse(refs.ResolvedCustomerId) : (Guid?)null,
                        SellerUserId = refs.ResolvedSellerId != null ? Guid.Parse(refs.ResolvedSellerId) : (Guid?)null,
                        SaleNumber = aggregate.Sale.LegacySaleNumber,
                        Type = "sale",
                        Status = aggregate.Sale.Status.ToLowerInvariant(),
                        FiscalStatus = "none",
                        SubtotalAmount = aggregate.Sale.SubtotalAmount,
                        DiscountAmount = aggregate.Sale.DiscountAmount,
                        TotalAmount = aggregate.Sale.TotalAmount,
                        Notes = aggregate.Sale.Notes,
                        SoldAt = aggregate.Sale.SoldAt,
                        CancelledAt = aggregate.Sale.CancelledAt,
                        CancelReason = aggregate.Sale.CancelReason
                    };

                    _dbContext.Sales.Add(targetSale);

                    // Add items
                    for (int i = 0; i < aggregate.Items.Count; i++)
                    {
                        var item = aggregate.Items[i];
                        var resolved = itemRefs[i];
                        var targetItemId = Guid.NewGuid();

                        var targetItem = new SaleItem
                        {
                            Id = targetItemId,
                            TenantId = tenantGuid,
                            BranchId = targetSale.BranchId,
                            SaleId = targetSaleId,
                            ProductId = resolved.ProductId != null ? Guid.Parse(resolved.ProductId) : (Guid?)null,
                            ProductVariantId = resolved.VariantId != null ? Guid.Parse(resolved.VariantId) : (Guid?)null,
                            Description = item.Description,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            LineTotal = item.LineTotal,
                            DiscountValue = item.DiscountAmount
                        };

                        if (targetItem.ProductVariantId.HasValue)
                        {
                            var variantGuid = targetItem.ProductVariantId.Value;
                            var variant = await _dbContext.Set<ProductVariant>()
                                .IgnoreQueryFilters()
                                .FirstOrDefaultAsync(v => v.Id == variantGuid, cancellationToken);

                            if (variant == null || variant.ProductId != targetItem.ProductId || variant.TenantId != tenantGuid)
                            {
                                throw new Exception("MIG-SALE-003 — variante incompatível ou não resolvida");
                            }
                        }

                        _dbContext.SaleItems.Add(targetItem);

                        // Traceability link for item
                        _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
                        {
                            TenantId = tenantGuid,
                            MigrationJobId = jobId,
                            SourceTableName = "venda_item",
                            SourcePrimaryKey = item.SourcePrimaryKey,
                            TargetTableName = "sale_items",
                            TargetRecordId = targetItemId.ToString(),
                            EntityType = "SaleItem",
                            EntityId = targetItemId,
                            ImportedHash = currentBusinessHash,
                            ImportedByUserId = userId
                        });
                    }

                    // Add payments
                    foreach (var p in aggregate.Payments)
                    {
                        var targetPaymentId = Guid.NewGuid();
                        var targetPayment = new SalePayment
                        {
                            Id = targetPaymentId,
                            TenantId = tenantGuid,
                            BranchId = targetSale.BranchId,
                            SaleId = targetSaleId,
                            Method = p.PaymentMethod.ToLowerInvariant(),
                            Amount = p.Amount,
                            PaidAt = p.PaidAt,
                            Notes = p.CashSessionReference
                        };

                        _dbContext.SalePayments.Add(targetPayment);

                        // Traceability link for payment
                        _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
                        {
                            TenantId = tenantGuid,
                            MigrationJobId = jobId,
                            SourceTableName = "venda_pagto",
                            SourcePrimaryKey = p.SourcePrimaryKey,
                            TargetTableName = "sale_payments",
                            TargetRecordId = targetPaymentId.ToString(),
                            EntityType = "SalePayment",
                            EntityId = targetPaymentId,
                            ImportedHash = currentBusinessHash,
                            ImportedByUserId = userId
                        });
                    }

                    // Add receivables
                    foreach (var r in aggregate.Receivables)
                    {
                        var targetReceivableId = Guid.NewGuid();
                        var targetReceivable = new FinancialReceivable
                        {
                            Id = targetReceivableId,
                            TenantId = tenantGuid,
                            BranchId = targetSale.BranchId,
                            CustomerId = targetSale.CustomerId,
                            SaleId = targetSaleId,
                            Description = $"Installment {r.InstallmentNumber} for Sale {targetSale.SaleNumber}",
                            Amount = r.PrincipalAmount,
                            IssueDate = DateOnly.FromDateTime(targetSale.SoldAt?.DateTime ?? DateTime.UtcNow),
                            DueDate = DateOnly.FromDateTime(r.DueDate.DateTime),
                            PaidDate = r.PaidAt.HasValue ? DateOnly.FromDateTime(r.PaidAt.Value.DateTime) : null,
                            Status = r.Status.ToLowerInvariant(),
                            Source = "migration",
                            PaymentMethod = "installment",
                            PaidAmount = r.PaidAmount,
                            InstallmentNumber = r.InstallmentNumber,
                            TotalInstallments = aggregate.Receivables.Count
                        };

                        _dbContext.FinancialReceivables.Add(targetReceivable);

                        // Traceability link for receivable
                        _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
                        {
                            TenantId = tenantGuid,
                            MigrationJobId = jobId,
                            SourceTableName = "receber",
                            SourcePrimaryKey = r.SourcePrimaryKey,
                            TargetTableName = "financial_receivables",
                            TargetRecordId = targetReceivableId.ToString(),
                            EntityType = "FinancialReceivable",
                            EntityId = targetReceivableId,
                            ImportedHash = currentBusinessHash,
                            ImportedByUserId = userId
                        });
                    }

                    // Traceability link for sale
                    _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
                    {
                        TenantId = tenantGuid,
                        MigrationJobId = jobId,
                        SourceTableName = "venda",
                        SourcePrimaryKey = aggregate.Sale.SourcePrimaryKey,
                        TargetTableName = "sales",
                        TargetRecordId = targetSaleId.ToString(),
                        EntityType = "Sale",
                        EntityId = targetSaleId,
                        ImportedHash = currentBusinessHash,
                        ImportedByUserId = userId
                    });

                    await _dbContext.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }

                inserted++;
                logs.Add($"[Success] Venda promovida com sucesso. Target ID: {aggregate.Sale.SourcePrimaryKey}");
            }
            catch (Exception ex)
            {
                failed++;
                logs.Add($"[Failed] Erro ao promover venda {aggregate.Sale.SourcePrimaryKey}: {ex.Message}");
            }
        }

        return new PromotionStats(
            TotalProcessed: total,
            Skipped: skipped,
            Inserted: inserted,
            Updated: updated,
            Failed: failed,
            Logs: logs
        );
    }
}
