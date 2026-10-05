using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record MigrationDryRunContext(
    Guid TenantId,
    Guid UserId,
    Guid TargetBranchId);

public record MigrationDryRunResult(
    bool Success,
    int ValidRecordsCount,
    int QuarantinedRecordsCount,
    int DuplicateRecordsCount,
    string SummaryReport);

public interface IMigrationDryRunService
{
    Task<MigrationDryRunResult> ExecuteAsync(
        Guid migrationJobId,
        MigrationDryRunContext context,
        CancellationToken cancellationToken);
}
