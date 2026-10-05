using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Forecast;

public sealed record ForecastBaselineSnapshotDto(
    Guid TenantId,
    Guid? BranchId,
    int FiscalYear,
    Guid? ActiveBudgetRevisionId,
    int? ActiveBudgetRevisionNumber,
    decimal BaseAccruedRevenue,
    decimal BaseAccruedExpenses,
    decimal BaseCashInflow,
    decimal BaseCashOutflow,
    decimal ExpectedCardSettlementInflow,
    string FullSha256BaselineHash,
    DateTimeOffset CutoffAt
);

public interface IForecastBaselineProvider
{
    /// <summary>
    /// Resolve o snapshot oficial da baseline partindo de Budget Ativo + Cutoff DRE + Fluxo de Caixa Oficial + CardSettlementExpected
    /// </summary>
    Task<ForecastBaselineSnapshotDto> ResolveBaselineSnapshotAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        CancellationToken cancellationToken = default);
}
