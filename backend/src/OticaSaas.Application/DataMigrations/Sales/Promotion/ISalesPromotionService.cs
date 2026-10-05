using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Promotion;

public record PromotionStats(
    int TotalProcessed,
    int Skipped,
    int Inserted,
    int Updated,
    int Failed,
    List<string> Logs);

public interface ISalesPromotionService
{
    Task<PromotionStats> PromoteSalesAsync(
        List<CanonicalSaleAggregate> aggregates,
        string tenantId,
        string branchId,
        Guid jobId,
        Guid userId,
        string approvedBlueprintHash,
        string salesPromotionPlanHash,
        CancellationToken cancellationToken);
}
