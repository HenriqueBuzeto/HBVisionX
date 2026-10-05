using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Sales.Orchestration;

public record RollbackSummary(
    int RevertedCount,
    int ConflictCount,
    int ExternalRecordsAffected,
    List<string> Logs);

public interface ISalesRollbackService
{
    Task<RollbackSummary> RollbackSalesJobAsync(
        Guid jobId,
        string tenantId,
        CancellationToken cancellationToken);
}
