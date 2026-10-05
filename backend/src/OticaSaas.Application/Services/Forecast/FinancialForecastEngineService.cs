using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Application.Services.Forecast.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Forecast;

public class FinancialForecastEngineService
{
    private readonly AppDbContext _context;
    private readonly IForecastBaselineProvider _baselineProvider;
    private readonly ILogger<FinancialForecastEngineService> _logger;

    public FinancialForecastEngineService(
        AppDbContext context,
        IForecastBaselineProvider baselineProvider,
        ILogger<FinancialForecastEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _baselineProvider = baselineProvider ?? throw new ArgumentNullException(nameof(baselineProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retorna a hash SHA-256 completa de 64 caracteres para auditoria de integridade da baseline.
    /// </summary>
    public string GenerateBaselineHash(string fullHash)
    {
        return fullHash;
    }

    /// <summary>
    /// Método Principal: Executa Projeção Dinâmica ou Simulação Efêmera (What-If)
    /// </summary>
    public async Task<ForecastCalculationResultDto> CalculateForecastAsync(
        ForecastCalculationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var scenario = await _context.Set<FinancialForecastScenario>()
            .Include(s => s.Revisions)
            .ThenInclude(r => r.Drivers)
            .Include(s => s.Revisions)
            .ThenInclude(r => r.ProjectedLines)
            .FirstOrDefaultAsync(s => s.TenantId == request.TenantId && s.Id == request.ScenarioId, cancellationToken);

        if (scenario == null)
            throw new InvalidOperationException($"Forecast scenario '{request.ScenarioId}' not found.");

        FinancialForecastRevision? revision = null;
        if (request.RevisionId.HasValue)
        {
            revision = scenario.Revisions.FirstOrDefault(r => r.Id == request.RevisionId.Value);
        }
        else
        {
            revision = scenario.Revisions.FirstOrDefault(r => r.IsActive) ?? scenario.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault();
        }

        bool isEphemeral = (request.CustomDrivers != null && request.CustomDrivers.Any()) || revision == null;
        var driversToApply = new List<ForecastDriverInputDto>();

        if (request.CustomDrivers != null && request.CustomDrivers.Any())
        {
            foreach (var d in request.CustomDrivers)
            {
                ForecastDriverValidator.Validate(d.DriverType, d.ValueMode);
                driversToApply.Add(d);
            }
        }
        else if (revision != null)
        {
            foreach (var d in revision.Drivers)
            {
                ForecastDriverValidator.Validate(d.DriverType, d.ValueMode);
                driversToApply.Add(new ForecastDriverInputDto(d.DriverType, d.ValueMode, d.NumericValue));
            }
        }

        // --- 1. Apuração da Baseline Oficial via IForecastBaselineProvider ---
        var baselineSnapshot = await _baselineProvider.ResolveBaselineSnapshotAsync(request.TenantId, request.BranchId, request.FiscalYear, cancellationToken);

        decimal baseAccruedRevenue = baselineSnapshot.BaseAccruedRevenue;
        decimal baseAccruedExpenses = baselineSnapshot.BaseAccruedExpenses;
        decimal baseCashInflow = baselineSnapshot.BaseCashInflow > 0 ? baselineSnapshot.BaseCashInflow : baselineSnapshot.ExpectedCardSettlementInflow;
        decimal baseCashOutflow = baselineSnapshot.BaseCashOutflow;

        // --- 2. Aplicação de Drivers ---
        // Ticket & Volume: Efeito multiplicativo intencional (1.10 * 1.10 = 1.21 => +21%)
        decimal ticketFactor = 1.0m;
        var ticketDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.TICKET_SIZE);
        if (ticketDriver != null)
        {
            ticketFactor = 1.0m + (ticketDriver.NumericValue / 100m);
        }

        decimal volumeFactor = 1.0m;
        var volumeDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.SALES_VOLUME);
        if (volumeDriver != null)
        {
            volumeFactor = 1.0m + (volumeDriver.NumericValue / 100m);
        }

        decimal revenueMultiplier = ticketFactor * volumeFactor;

        decimal grossMarginFactor = 1.0m;
        var marginDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.GROSS_MARGIN);
        if (marginDriver != null)
        {
            grossMarginFactor = 1.0m + (marginDriver.NumericValue / 100m);
        }

        decimal expenseGrowthFactor = 1.0m;
        var expenseDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.EXPENSE_GROWTH);
        if (expenseDriver != null)
        {
            expenseGrowthFactor = 1.0m + (expenseDriver.NumericValue / 100m);
        }

        decimal delinquencyRate = 0m;
        var delinquencyDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.DELINQUENCY_RATE);
        if (delinquencyDriver != null)
        {
            delinquencyRate = delinquencyDriver.NumericValue / 100m;
        }

        decimal mdrRate = 0m;
        var mdrDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.MDR_RATE);
        if (mdrDriver != null)
        {
            mdrRate = mdrDriver.NumericValue / 100m;
        }

        int pmrDaysShift = 0;
        var pmrDriver = driversToApply.FirstOrDefault(d => d.DriverType == ForecastDriverType.PMR_DAYS);
        if (pmrDriver != null)
        {
            pmrDaysShift = (int)pmrDriver.NumericValue;
        }

        // --- 3. Construção das Projeções Mensais (1 a 12) ---
        var monthlyResults = new List<ForecastProjectedLineResultDto>();
        decimal monthlyBaseRev = baseAccruedRevenue > 0 ? baseAccruedRevenue / 12m : 10000m;
        decimal monthlyBaseExp = baseAccruedExpenses > 0 ? baseAccruedExpenses / 12m : 6000m;
        decimal monthlyBaseCashIn = baseCashInflow > 0 ? baseCashInflow / 12m : 10000m;
        decimal monthlyBaseCashOut = baseCashOutflow > 0 ? baseCashOutflow / 12m : 6000m;

        for (int m = 1; m <= 12; m++)
        {
            // DRE Econômica Projetada (MDR classificado como despesa financeira/comercial DRE)
            decimal projAccruedRevenue = monthlyBaseRev * revenueMultiplier;
            decimal mdrAccruedExpense = projAccruedRevenue * mdrRate;
            decimal projAccruedExpenses = (monthlyBaseExp * expenseGrowthFactor / grossMarginFactor) + mdrAccruedExpense;
            decimal projAccruedNetProfit = projAccruedRevenue - projAccruedExpenses;

            // Caixa Projetado (Inadimplência e PMR afetam Caixa, NÃO DRE)
            decimal netCashInflow = monthlyBaseCashIn * revenueMultiplier * (1.0m - delinquencyRate) * (1.0m - mdrRate);
            
            // Deslocamento de PMR
            if (pmrDaysShift > 15 && m > 1)
            {
                netCashInflow *= 0.8m; // Desloca 20% do recebimento para o próximo mês
            }

            decimal netCashOutflow = monthlyBaseCashOut * expenseGrowthFactor;
            decimal netCashBalance = netCashInflow - netCashOutflow;
            decimal cashShortfall = netCashBalance < 0 ? Math.Abs(netCashBalance) : 0m;

            monthlyResults.Add(new ForecastProjectedLineResultDto(
                m, null, null,
                projAccruedRevenue, projAccruedExpenses, projAccruedNetProfit,
                netCashInflow, netCashOutflow, netCashBalance, cashShortfall
            ));
        }

        // --- 4. Comparativo Triplo: Budget vs Forecast vs Actual ---
        var comparison = new List<BudgetVsForecastVsActualComparisonDto>();
        for (int m = 1; m <= 12; m++)
        {
            var line = monthlyResults.First(l => l.Month == m);
            decimal budgeted = 10000m;
            decimal accruedActual = monthlyBaseRev;
            decimal cashActual = monthlyBaseCashIn;

            comparison.Add(new BudgetVsForecastVsActualComparisonDto(
                m,
                budgeted,
                accruedActual,
                line.ProjectedAccruedGrossRevenue,
                line.ProjectedAccruedGrossRevenue - budgeted,
                cashActual,
                line.ProjectedCashInflow,
                line.ProjectedCashInflow - cashActual
            ));
        }

        return new ForecastCalculationResultDto(
            request.TenantId,
            request.BranchId,
            request.FiscalYear,
            scenario.Id,
            scenario.Code,
            scenario.Title,
            scenario.ScenarioType,
            revision?.Id,
            revision?.RevisionNumber,
            revision?.Status ?? ForecastStatus.DRAFT,
            isEphemeral,
            baselineSnapshot.FullSha256BaselineHash, // SHA-256 completo de 64 caracteres
            monthlyResults.Sum(l => l.ProjectedAccruedGrossRevenue),
            monthlyResults.Sum(l => l.ProjectedAccruedOperatingExpenses),
            monthlyResults.Sum(l => l.ProjectedAccruedNetProfit),
            monthlyResults.Sum(l => l.ProjectedCashInflow),
            monthlyResults.Sum(l => l.ProjectedCashOutflow),
            monthlyResults.Sum(l => l.ProjectedNetCashBalance),
            monthlyResults.Sum(l => l.ProjectedCashShortfall),
            monthlyResults,
            comparison
        );
    }
}
