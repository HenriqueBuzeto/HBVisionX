using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Sales.Orchestration;

public sealed class SalesRollbackService : ISalesRollbackService
{
    private readonly AppDbContext _dbContext;

    public SalesRollbackService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RollbackSummary> RollbackSalesJobAsync(
        Guid jobId,
        string tenantId,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);
        var logs = new List<string>();
        int reverted = 0;
        int conflicts = 0;
        int externalAffected = 0;

        logs.Add($"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}] Iniciando reversão física (Rollback) de lote de Vendas...");

        // 1. Get all imported entities for this job
        var importedEntities = await _dbContext.MigrationImportedEntities
            .IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantGuid && m.MigrationJobId == jobId)
            .ToListAsync(cancellationToken);

        // Group by sale key to process atomically per sale
        var salesToRevert = importedEntities
            .Where(m => m.EntityType == "Sale")
            .ToList();

        foreach (var saleLink in salesToRevert)
        {
            var targetSaleId = saleLink.EntityId;
            logs.Add($"\n--- Revertendo Venda Target ID: {targetSaleId} ---");

            try
            {
                // Fetch the sale from DB
                var sale = await _dbContext.Sales
                    .IgnoreQueryFilters()
                    .Include(s => s.Items)
                    .FirstOrDefaultAsync(s => s.Id == targetSaleId, cancellationToken);

                if (sale == null)
                {
                    reverted++;
                    logs.Add($"[Skip] Venda no target já não existe.");
                    continue;
                }

                // Check for conflict: 1. Status modified?
                if (sale.Status != "completed" && sale.Status != "cancelled")
                {
                    conflicts++;
                    logs.Add($"[Conflict] Venda possui status modificado ({sale.Status}). Rollback bloqueado.");
                    continue;
                }

                // Check for conflict: 2. Has receivable payments or allocations?
                var receivables = await _dbContext.FinancialReceivables
                    .IgnoreQueryFilters()
                    .Where(r => r.SaleId == targetSaleId)
                    .ToListAsync(cancellationToken);

                bool hasFinancialActivity = false;
                foreach (var rec in receivables)
                {
                    // If remaining amount != effective amount (or original amount), or paid amount > 0, or paidDate is set, or there are payment allocations/payments
                    if (rec.PaidAmount > 0 || rec.RemainingAmount != rec.EffectiveAmount || rec.PaidDate.HasValue)
                    {
                        hasFinancialActivity = true;
                        break;
                    }

                    var allocationsCount = await _dbContext.Set<ReceivablePaymentAllocation>()
                        .IgnoreQueryFilters()
                        .CountAsync(a => a.FinancialReceivableId == rec.Id, cancellationToken);
                    if (allocationsCount > 0)
                    {
                        hasFinancialActivity = true;
                        break;
                    }
                }

                if (hasFinancialActivity)
                {
                    conflicts++;
                    logs.Add($"[Conflict] Contas a receber vinculadas possuem baixa parcial ou conciliação ativa. Rollback bloqueado.");
                    continue;
                }

                // 3. Atomicity: Database transaction per sale rollback
                IDbContextTransaction? transaction = null;
                try
                {
                    transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
                }
                catch { }

                try
                {
                    // Fetch all items, payments, receivables linked
                    var payments = await _dbContext.SalePayments
                        .IgnoreQueryFilters()
                        .Where(p => p.SaleId == targetSaleId)
                        .ToListAsync(cancellationToken);

                    var items = sale.Items;

                    // Delete in reverse dependency order:
                    // 1. Receivables
                    _dbContext.FinancialReceivables.RemoveRange(receivables);

                    // 2. Payments
                    _dbContext.SalePayments.RemoveRange(payments);

                    // 3. Items
                    _dbContext.SaleItems.RemoveRange(items);

                    // 4. Sale
                    _dbContext.Sales.Remove(sale);

                    // 5. Clean up tracking entities in this sale aggregate
                    var saleKeys = new[] { targetSaleId }.Concat(items.Select(i => i.Id)).Concat(payments.Select(p => p.Id)).Concat(receivables.Select(r => r.Id));
                    var linksToRemove = importedEntities.Where(m => saleKeys.Contains(m.EntityId)).ToList();
                    _dbContext.MigrationImportedEntities.RemoveRange(linksToRemove);

                    await _dbContext.SaveChangesAsync(cancellationToken);
                    if (transaction is { } tCommit)
                    {
                        await tCommit.CommitAsync(cancellationToken);
                        await tCommit.DisposeAsync();
                    }
                }
                catch
                {
                    if (transaction is { } tRollback)
                    {
                        await tRollback.RollbackAsync(cancellationToken);
                        await tRollback.DisposeAsync();
                    }
                    throw;
                }

                reverted++;
                logs.Add($"[Success] Rollback de venda concluído com sucesso.");
            }
            catch (Exception ex)
            {
                conflicts++;
                logs.Add($"[Error] Falha ao reverter venda {targetSaleId}: {ex.Message}");
            }
        }

        return new RollbackSummary(
            RevertedCount: reverted,
            ConflictCount: conflicts,
            ExternalRecordsAffected: externalAffected,
            Logs: logs
        );
    }
}
