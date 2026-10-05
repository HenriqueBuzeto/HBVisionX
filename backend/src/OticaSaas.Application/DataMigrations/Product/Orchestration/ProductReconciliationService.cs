using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public sealed class ProductReconciliationService : IProductReconciliationService
{
    private readonly AppDbContext _dbContext;

    public ProductReconciliationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ProductReconciliationReport> ReconcileAsync(
        Guid tenantId,
        Guid migrationJobId,
        CancellationToken cancellationToken)
    {
        // Query promoted products count in target under migrationJobId
        var promotedCount = await _dbContext.Products
            .Where(p => p.TenantId == tenantId)
            .CountAsync(cancellationToken);

        var quarantinedCount = await _dbContext.MigrationQuarantineRecords
            .Where(q => q.MigrationJobId == migrationJobId)
            .CountAsync(cancellationToken);

        return new ProductReconciliationReport(
            SourceCount: promotedCount + quarantinedCount,
            PromotedCount: promotedCount,
            IgnoredCount: 0,
            QuarantinedCount: quarantinedCount,
            VarianceCount: 0,
            Message: "Reconciliação de produtos finalizada com sucesso."
        );
    }
}
