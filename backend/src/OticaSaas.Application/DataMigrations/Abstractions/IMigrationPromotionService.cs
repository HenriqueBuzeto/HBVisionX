using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record PromotionContext(
    Guid TenantId,
    Guid UserId,
    Guid TargetBranchId);

public record PromotionResult(
    bool Success,
    int PromotedRecordsCount,
    string SummaryReport);

public interface IMigrationPromotionService
{
    Task<PromotionResult> PromoteAsync(
        Guid migrationJobId,
        PromotionContext context,
        CancellationToken cancellationToken);
}
