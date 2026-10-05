using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record ReconciliationMetrics(
    int SourceCount,
    int StagedCount,
    int ValidCount,
    int InsertedCount,
    int UpdatedCount,
    int MergedCount,
    int IgnoredCount,
    int QuarantinedCount,
    int FailedDataCount,
    int TechnicalFailureCount);

public record ReconciliationResult(
    bool IsBalanced,
    string Report,
    ReconciliationMetrics Metrics);

public interface IMigrationReconciliationService
{
    Task<ReconciliationResult> ReconcileEntityAsync(
        Guid jobId,
        Guid tenantId,
        string entityName,
        CancellationToken cancellationToken);

    Task<ReconciliationResult> ReconcileJobAsync(
        Guid jobId,
        Guid tenantId,
        CancellationToken cancellationToken);
}
