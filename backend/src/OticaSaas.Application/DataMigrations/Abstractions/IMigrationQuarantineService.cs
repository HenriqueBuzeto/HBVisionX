using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record MigrationQuarantineEntry(
    Guid TenantId,
    Guid BranchId,
    Guid MigrationJobId,
    Guid DryRunId,
    Guid BatchId,
    string SourceTable,
    string SourcePrimaryKey,
    string TargetEntity,
    string TargetField,
    string OriginalValueMasked,
    string TransformedValueMasked,
    string ErrorCode,
    string ErrorMessage,
    string Severity,
    string SuggestedAction);

public interface IMigrationQuarantineService
{
    Task QuarantineAsync(
        MigrationQuarantineEntry entry,
        CancellationToken cancellationToken);
}
