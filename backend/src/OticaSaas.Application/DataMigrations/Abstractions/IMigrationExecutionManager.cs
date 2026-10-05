using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record ExecutionControlResult(
    bool Success,
    string Message);

public interface IMigrationExecutionManager
{
    Task<ExecutionControlResult> RequestPauseAsync(
        Guid jobId,
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<ExecutionControlResult> ResumeAsync(
        Guid jobId,
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<ExecutionControlResult> RequestCancelAsync(
        Guid jobId,
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);
}
