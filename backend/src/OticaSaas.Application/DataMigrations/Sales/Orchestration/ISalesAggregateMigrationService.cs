using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Sales.Orchestration;

public record DryRunSummary(
    int TotalSaleAggregates,
    int ReadyForPromotion,
    int HistoricalOnly,
    int IgnoredWithJustification,
    int Quarantined,
    int Conflict,
    int ManualReview,
    int TechnicalFailureCount,
    string ReconciliationStatus,
    string SalesPromotionPlanHash,
    List<string> Logs);

public interface ISalesAggregateMigrationService
{
    Task<DryRunSummary> ExecuteDryRunAsync(
        string connectionString,
        string tenantId,
        string branchId,
        string approvedBlueprintHash,
        CancellationToken cancellationToken);
}
