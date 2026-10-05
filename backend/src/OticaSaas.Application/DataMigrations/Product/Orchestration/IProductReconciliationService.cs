using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public record ProductReconciliationReport(
    int SourceCount,
    int PromotedCount,
    int IgnoredCount,
    int QuarantinedCount,
    int VarianceCount,
    string Message);

public interface IProductReconciliationService
{
    Task<ProductReconciliationReport> ReconcileAsync(
        Guid tenantId,
        Guid migrationJobId,
        CancellationToken cancellationToken);
}
