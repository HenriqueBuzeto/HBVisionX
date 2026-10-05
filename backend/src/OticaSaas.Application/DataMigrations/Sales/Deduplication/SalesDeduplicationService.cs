using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Sales.Deduplication;

public sealed class SalesDeduplicationService : ISalesDeduplicationService
{
    private readonly AppDbContext _dbContext;

    public SalesDeduplicationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DeduplicationResult> CheckDeduplicationAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        string branchId,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);
        var branchGuid = Guid.Parse(branchId);

        // 1. Check MigrationImportedEntity + SourcePrimaryKey
        var imported = await _dbContext.MigrationImportedEntities
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                      m.SourceTableName == "venda" &&
                                      m.SourcePrimaryKey == aggregate.Sale.SourcePrimaryKey, cancellationToken);
        if (imported != null)
        {
            return new DeduplicationResult("Skip", $"Sale already imported under target ID: {imported.EntityId}");
        }

        // 2. Check tenant_id + branch_id + sale_number
        if (!string.IsNullOrEmpty(aggregate.Sale.LegacySaleNumber))
        {
            var duplicateNumber = await _dbContext.Sales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.TenantId == tenantGuid &&
                                          s.BranchId == branchGuid &&
                                          s.SaleNumber == aggregate.Sale.LegacySaleNumber, cancellationToken);
            if (duplicateNumber != null)
            {
                return new DeduplicationResult("Conflict", $"Sale number conflict: {aggregate.Sale.LegacySaleNumber} already exists in branch.");
            }
        }

        // 3. Same date + client + total -> ManualReview candidate (suspicious identical double post)
        if (aggregate.Sale.SoldAt.HasValue && !string.IsNullOrEmpty(aggregate.Sale.CustomerReference))
        {
            // Resolve customer id legacy
            var clientMap = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "cliente" &&
                                          m.SourcePrimaryKey == aggregate.Sale.CustomerReference, cancellationToken);

            if (clientMap != null)
            {
                var suspicious = await _dbContext.Sales
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.TenantId == tenantGuid &&
                                              s.CustomerId == clientMap.EntityId &&
                                              s.TotalAmount == aggregate.Sale.TotalAmount &&
                                              s.SoldAt == aggregate.Sale.SoldAt, cancellationToken);
                if (suspicious != null)
                {
                    return new DeduplicationResult("ManualReview", "Suspicious double post: same customer, date, and total amount.");
                }
            }
        }

        return new DeduplicationResult("Insert", null);
    }
}
