using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Deduplication;

public record DeduplicationResult(
    string Action, // Insert, Skip, Conflict, ManualReview
    string? Message);

public interface ISalesDeduplicationService
{
    Task<DeduplicationResult> CheckDeduplicationAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        string branchId,
        CancellationToken cancellationToken);
}
