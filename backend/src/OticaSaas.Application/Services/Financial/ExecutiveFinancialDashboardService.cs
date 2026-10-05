using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Financial;

public sealed record FinancialDashboardFilter(
    Guid TenantId,
    Guid? BranchId,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IncludeAllBranches = false
);

public sealed record KpiMetricDto(
    string Key,
    string Label,
    decimal CurrentValue,
    decimal PreviousValue,
    decimal? VariationPercent,
    bool ComparisonAvailable,
    string Format, // "currency", "number", "percent"
    string DrillDownUrl
);

public sealed record FinancialDashboardExecutiveSummaryDto(
    KpiMetricDto GrossRevenue,
    KpiMetricDto NetRealizedInflow,
    KpiMetricDto AverageTicket,
    KpiMetricDto OverdueReceivables,
    KpiMetricDto OverduePayables,
    KpiMetricDto ConsolidatedCurrentBalance,
    KpiMetricDto Projected30DaysBalance,
    KpiMetricDto AcquirerFeeDiscrepancy,
    SalesGoalStatusDto SalesGoal
);

public sealed record SalesGoalStatusDto(
    decimal TargetAmount,
    decimal AchievedAmount,
    decimal AchievedPercent,
    decimal ProjectedClosingAmount
);

public sealed record RevenueVsCashFlowPointDto(
    string DateFormatted,
    decimal GrossSales,
    decimal RealizedInflows,
    decimal RealizedOutflows
);

public sealed record PaymentMethodBreakdownDto(
    string Method,
    decimal TotalAmount,
    decimal Percentage
);

public sealed class ExecutiveFinancialDashboardService
{
    private readonly AppDbContext _context;
    private readonly CashFlowConsolidatedService _cashFlowService;

    public ExecutiveFinancialDashboardService(AppDbContext context, CashFlowConsolidatedService cashFlowService)
    {
        _context = context;
        _cashFlowService = cashFlowService;
    }

    public async Task<FinancialDashboardExecutiveSummaryDto> GetExecutiveSummaryAsync(
        FinancialDashboardFilter filter,
        CancellationToken cancellationToken = default)
    {
        var (prevStart, prevEnd) = GetPreviousPeriod(filter.StartDate, filter.EndDate);

        // 1. Faturamento Bruto (Vendas Concluídas)
        var startUtc = new DateTimeOffset(filter.StartDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var endUtc = new DateTimeOffset(filter.EndDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
        var prevStartUtc = new DateTimeOffset(prevStart.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var prevEndUtc = new DateTimeOffset(prevEnd.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        var salesCurrentQuery = _context.Sales.AsNoTracking()
            .Where(s => s.TenantId == filter.TenantId && s.Status == "completed" && s.SoldAt >= startUtc && s.SoldAt <= endUtc);
        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            salesCurrentQuery = salesCurrentQuery.Where(s => s.BranchId == filter.BranchId.Value);

        var salesPrevQuery = _context.Sales.AsNoTracking()
            .Where(s => s.TenantId == filter.TenantId && s.Status == "completed" && s.SoldAt >= prevStartUtc && s.SoldAt <= prevEndUtc);
        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            salesPrevQuery = salesPrevQuery.Where(s => s.BranchId == filter.BranchId.Value);

        var currGrossRevenue = await salesCurrentQuery.SumAsync(s => s.TotalAmount, cancellationToken);
        var prevGrossRevenue = await salesPrevQuery.SumAsync(s => s.TotalAmount, cancellationToken);
        var currSalesCount = await salesCurrentQuery.CountAsync(cancellationToken);
        var prevSalesCount = await salesPrevQuery.CountAsync(cancellationToken);

        var currTicket = currSalesCount > 0 ? currGrossRevenue / currSalesCount : 0m;
        var prevTicket = prevSalesCount > 0 ? prevGrossRevenue / prevSalesCount : 0m;

        // 2. Recebimentos e Pagamentos via Fluxo de Caixa Consolidado Oficial
        var defaultBranch = filter.BranchId ?? Guid.Empty;
        var cashFlowSummaryCurr = await _cashFlowService.GetConsolidatedAsync(
            new CashFlowFilter(filter.TenantId, defaultBranch, filter.StartDate, filter.EndDate), cancellationToken);

        var cashFlowSummaryPrev = await _cashFlowService.GetConsolidatedAsync(
            new CashFlowFilter(filter.TenantId, defaultBranch, prevStart, prevEnd), cancellationToken);

        // 3. Recebíveis e Payables Vencidos
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdueReceivablesQuery = _context.FinancialReceivables.AsNoTracking()
            .Where(r => r.TenantId == filter.TenantId && (r.Status == "open" || r.Status == "OPEN" || r.Status == "partially_paid" || r.Status == "PARTIALLY_PAID") && r.DueDate < today && r.DeletedAt == null);
        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            overdueReceivablesQuery = overdueReceivablesQuery.Where(r => r.BranchId == filter.BranchId.Value);

        var currOverdueRec = await overdueReceivablesQuery.SumAsync(r => r.Amount - r.PaidAmount, cancellationToken);

        var overduePayablesQuery = _context.FinancialPayables.AsNoTracking()
            .Where(p => p.TenantId == filter.TenantId && (p.Status == "open" || p.Status == "OPEN" || p.Status == "partially_paid" || p.Status == "PARTIALLY_PAID") && p.DueDate < today && p.DeletedAt == null);
        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            overduePayablesQuery = overduePayablesQuery.Where(p => p.BranchId == filter.BranchId.Value);

        var currOverduePay = await overduePayablesQuery.SumAsync(p => p.Amount, cancellationToken);

        // 4. Divergência MDR Acumulada Adquirentes
        var mdrDiscrepancyQuery = _context.AcquirerStatementItems.AsNoTracking()
            .Where(i => i.TenantId == filter.TenantId && i.Status == Domain.Entities.Enums.AcquirerStatementItemStatus.DIVERGENT);
        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            mdrDiscrepancyQuery = mdrDiscrepancyQuery.Where(i => i.BranchId == filter.BranchId.Value);

        var currMdrDisc = await mdrDiscrepancyQuery.SumAsync(i => i.FeeDiscrepancyAmount, cancellationToken);

        // 5. Metas Comerciais
        var salesGoal = await BuildSalesGoalStatusAsync(filter.TenantId, filter.BranchId, filter.StartDate, filter.EndDate, currGrossRevenue, cancellationToken);

        return new FinancialDashboardExecutiveSummaryDto(
            GrossRevenue: BuildKpi("gross_revenue", "Faturamento Bruto", currGrossRevenue, prevGrossRevenue, "currency", "/vendas?status=completed"),
            NetRealizedInflow: BuildKpi("net_realized_inflow", "Recebimento Líquido Realizado", cashFlowSummaryCurr.Summary.RealizedInflows, cashFlowSummaryPrev.Summary.RealizedInflows, "currency", "/financeiro/caixa"),
            AverageTicket: BuildKpi("average_ticket", "Ticket Médio", currTicket, prevTicket, "currency", "/vendas"),
            OverdueReceivables: BuildKpi("overdue_receivables", "Recebíveis Vencidos", currOverdueRec, 0m, "currency", "/financeiro/receber?status=OVERDUE"),
            OverduePayables: BuildKpi("overdue_payables", "Pagáveis Vencidos", currOverduePay, 0m, "currency", "/financeiro/pagar?status=OVERDUE"),
            ConsolidatedCurrentBalance: BuildKpi("current_balance", "Saldo de Caixa Consolidado", cashFlowSummaryCurr.Summary.CurrentBalance, cashFlowSummaryPrev.Summary.CurrentBalance, "currency", "/financeiro/caixa"),
            Projected30DaysBalance: BuildKpi("projected_balance", "Saldo Projetado (30D)", cashFlowSummaryCurr.Summary.ProjectedClosingBalance, cashFlowSummaryPrev.Summary.ProjectedClosingBalance, "currency", "/financeiro/fluxo-caixa"),
            AcquirerFeeDiscrepancy: BuildKpi("acquirer_mdr_discrepancy", "Divergência MDR Adquirentes", currMdrDisc, 0m, "currency", "/financeiro/conciliacao?tab=adquirente&status=DIVERGENT"),
            SalesGoal: salesGoal
        );
    }

    private static (DateOnly Start, DateOnly End) GetPreviousPeriod(DateOnly start, DateOnly end)
    {
        var days = end.DayNumber - start.DayNumber + 1;
        return (start.AddDays(-days), end.AddDays(-days));
    }

    private static KpiMetricDto BuildKpi(string key, string label, decimal current, decimal previous, string format, string drillDownUrl)
    {
        if (previous == 0m)
        {
            return new KpiMetricDto(key, label, current, previous, null, false, format, drillDownUrl);
        }

        var variation = Math.Round(((current - previous) / Math.Abs(previous)) * 100m, 2);
        return new KpiMetricDto(key, label, current, previous, variation, true, format, drillDownUrl);
    }

    private async Task<SalesGoalStatusDto> BuildSalesGoalStatusAsync(
        Guid tenantId, Guid? branchId, DateOnly start, DateOnly end, decimal currentGross, CancellationToken cancellationToken)
    {
        var periodKey = $"{start.Year:D4}-{start.Month:D2}";
        var goalQuery = _context.SalesGoals.AsNoTracking()
            .Where(g => g.TenantId == tenantId && g.CompetencyPeriod == periodKey);
        if (branchId.HasValue)
            goalQuery = goalQuery.Where(g => g.BranchId == branchId.Value);

        var targetAmount = await goalQuery.SumAsync(g => g.TargetAmount, cancellationToken);
        if (targetAmount <= 0) targetAmount = 50000m; // Fallback valor meta padrão

        var percent = Math.Round((currentGross / targetAmount) * 100m, 2);

        var daysInMonth = DateTime.DaysInMonth(start.Year, start.Month);
        var currentDay = Math.Min(DateTime.UtcNow.Day, daysInMonth);
        var dailyAvg = currentDay > 0 ? currentGross / currentDay : 0m;
        var projected = dailyAvg * daysInMonth;

        return new SalesGoalStatusDto(targetAmount, currentGross, percent, projected);
    }
}
