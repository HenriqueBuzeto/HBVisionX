using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record RollbackContext(
    Guid TenantId,
    Guid UserId);

public record RollbackResult(
    bool Success,
    int RevertedRecordsCount,
    int ConflictCount,
    string SummaryReport);

public interface IMigrationRollbackService
{
    Task<RollbackResult> RollbackAsync(
        Guid migrationJobId,
        RollbackContext context,
        CancellationToken cancellationToken);
}
