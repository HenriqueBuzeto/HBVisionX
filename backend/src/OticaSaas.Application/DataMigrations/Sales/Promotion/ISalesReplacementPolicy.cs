using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Promotion;

public record ReplacementDecision(
    string Action, // Skip, Conflict, Overwrite
    string? Reason);

public interface ISalesReplacementPolicy
{
    Task<ReplacementDecision> EvaluateReplacementAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        string branchId,
        string currentBusinessHash,
        CancellationToken cancellationToken);
}
