using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public interface IMigrationStagingService
{
    Task CleanOldStagingDataAsync(
        Guid jobId,
        Guid tenantId,
        CancellationToken cancellationToken);
}
