using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public record ProductRollbackResult(
    bool Success,
    int CleanedCount,
    string Message);

public interface IProductRollbackService
{
    Task<ProductRollbackResult> ExecuteRollbackAsync(
        Guid tenantId,
        Guid migrationJobId,
        CancellationToken cancellationToken);
}
