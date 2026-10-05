using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Budget.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Budget;

public class FinancialBudgetEngineService
{
    private readonly AppDbContext _context;
    private readonly IBudgetActualSourceResolver _sourceResolver;
    private readonly ILogger<FinancialBudgetEngineService> _logger;

    public FinancialBudgetEngineService(
        AppDbContext context,
        IBudgetActualSourceResolver sourceResolver,
        ILogger<FinancialBudgetEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _sourceResolver = sourceResolver ?? throw new ArgumentNullException(nameof(sourceResolver));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Resolve a única revisão ACTIVE de forma determinística. Se houver mais de uma por erro de dados,
    /// ordena por RevisionNumber DESC e loga alerta. Se nenhuma estiver ACTIVE, retorna a mais recente.
    /// </summary>
    public async Task<FinancialBudgetRevision?> ResolveActiveRevisionAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        CancellationToken cancellationToken = default)
    {
        var revisionsQuery = _context.Set<FinancialBudgetRevision>()
            .Include(r => r.Budget)
            .Where(r => r.TenantId == tenantId && r.Budget!.FiscalYear == fiscalYear);

        if (branchId.HasValue)
        {
            revisionsQuery = revisionsQuery.Where(r => r.Budget!.BranchId == branchId.Value);
        }
        else
        {
            revisionsQuery = revisionsQuery.Where(r => r.Budget!.BranchId == null);
        }

        var revisions = await revisionsQuery.ToListAsync(cancellationToken);
        if (!revisions.Any()) return null;

        var activeRevisions = revisions.Where(r => r.IsActive).ToList();
        if (activeRevisions.Count > 1)
        {
            var conflictingIds = activeRevisions.Select(r => r.Id).ToList();
            _logger.LogError("Data anomaly detected: Multiple ACTIVE revisions found for Tenant {TenantId}, Branch {BranchId}, Year {Year}: [{ConflictingIds}]",
                tenantId, branchId, fiscalYear, string.Join(", ", conflictingIds));
            throw new BudgetActiveRevisionAmbiguityException(
                revisions.First().BudgetId,
                conflictingIds);
        }

        if (activeRevisions.Any()) return activeRevisions.First();

        return null;
    }

    /// <summary>
    /// Calcula o valor acumulado por Competência (Accrued / DRE) no período com suporte a BudgetNature
    /// </summary>
    public async Task<decimal> CalculateAccruedAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default)
    {
        return await _sourceResolver.CalculateAccruedAsync(tenantId, branchId, fiscalYear, month, nature, accountId, costCenterId, cancellationToken);
    }

    /// <summary>
    /// Calcula o realizado por Fluxo de Caixa (Paid / Cash) no período com suporte a BudgetNature
    /// </summary>
    public async Task<decimal> CalculateCashActualAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default)
    {
        return await _sourceResolver.CalculateCashActualAsync(tenantId, branchId, fiscalYear, month, nature, accountId, costCenterId, cancellationToken);
    }

    /// <summary>
    /// Calcula os compromissos abertos ainda NÃO reconhecidos na competência (Open Commitments net of Accrued) com suporte a BudgetNature.
    /// </summary>
    public async Task<decimal> CalculateOpenCommitmentsAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default)
    {
        return await _sourceResolver.CalculateOpenCommitmentsAsync(tenantId, branchId, fiscalYear, month, nature, accountId, costCenterId, cancellationToken);
    }

    /// <summary>
    /// Calcula o Saldo Orçamentário Disponível:
    /// Available = Budgeted - Accrued - OpenCommitmentsNotYetAccrued
    /// </summary>
    public decimal CalculateAvailableBudget(decimal budgetedAmount, decimal accruedAmount, decimal openCommitmentsAmount)
    {
        return budgetedAmount - accruedAmount - openCommitmentsAmount;
    }

    /// <summary>
    /// Calcula o Forecast de fechamento de forma separada do saldo disponível:
    /// Forecast = Accrued + OpenCommitments + Projeção de Tendência para meses restantes
    /// </summary>
    public decimal CalculateForecast(
        decimal budgetedAmount,
        decimal accruedAmount,
        decimal openCommitmentsAmount,
        int elapsedMonths,
        int totalMonths = 12)
    {
        if (elapsedMonths <= 0) return budgetedAmount;
        if (elapsedMonths >= totalMonths) return accruedAmount;

        decimal monthlyRunRate = (accruedAmount + openCommitmentsAmount) / elapsedMonths;
        int remainingMonths = totalMonths - elapsedMonths;
        
        return accruedAmount + openCommitmentsAmount + (monthlyRunRate * remainingMonths);
    }

    /// <summary>
    /// Avalia políticas de alertas orçamentários respeitando a direção (OVER_BUDGET para despesas vs UNDER_TARGET para receitas)
    /// </summary>
    public async Task<IReadOnlyList<BudgetAlertEvaluationDto>> EvaluateAlertsAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        decimal budgetedAmount,
        decimal actualAmount,
        CancellationToken cancellationToken = default)
    {
        var policiesQuery = _context.Set<BudgetAlertPolicy>()
            .Include(p => p.Budget)
            .Where(p => p.TenantId == tenantId && p.IsActive);

        var policies = await policiesQuery.ToListAsync(cancellationToken);
        if (branchId.HasValue)
        {
            policies = policies.Where(p => p.Budget == null || p.Budget.BranchId == branchId.Value || p.Budget.BranchId == null).ToList();
        }

        var evaluations = new List<BudgetAlertEvaluationDto>();

        foreach (var p in policies)
        {
            decimal deviationAmount = actualAmount - budgetedAmount;
            decimal deviationPercent = budgetedAmount > 0 ? (deviationAmount / budgetedAmount) * 100m : 0m;
            bool isTriggered = false;
            AlertSeverity severity = p.Severity;
            string message = string.Empty;

            if (p.Direction == AlertDirection.OVER_BUDGET)
            {
                if (deviationPercent >= p.ThresholdPercentage)
                {
                    isTriggered = true;
                    message = $"Orçamento excedido em {deviationPercent:F1}% (Limite: >= {p.ThresholdPercentage}%). Valor: R$ {actualAmount:N2} vs Orçado: R$ {budgetedAmount:N2}";
                }
            }
            else // AlertDirection.UNDER_TARGET
            {
                decimal deficitPercent = -deviationPercent;
                if (deficitPercent >= p.ThresholdPercentage)
                {
                    isTriggered = true;
                    message = $"Meta de receita não atingida por {deficitPercent:F1}% (Limite déficit: >= {p.ThresholdPercentage}%). Realizado: R$ {actualAmount:N2} vs Meta: R$ {budgetedAmount:N2}";
                }
            }

            evaluations.Add(new BudgetAlertEvaluationDto(
                p.Id,
                p.Budget?.Title ?? "Política de Alerta",
                severity,
                p.Direction,
                budgetedAmount,
                actualAmount,
                deviationAmount,
                deviationPercent,
                isTriggered,
                message
            ));
        }

        return evaluations;
    }

    /// <summary>
    /// Método consolidado de cálculo do Budget vs Actual para uma dada requisição
    /// </summary>
    public async Task<BudgetActualCalculationResultDto> CalculateBudgetvsActualAsync(
        BudgetCalculationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var revision = await ResolveActiveRevisionAsync(request.TenantId, request.BranchId, request.FiscalYear, cancellationToken);
        if (revision == null)
        {
            return new BudgetActualCalculationResultDto(
                request.TenantId, request.BranchId, request.FiscalYear, request.Month,
                Guid.Empty, 0, 0m, 0m, 0m, 0m, 0m, 0m,
                "NONE", "No active budget revision found", request.Basis, Array.Empty<BudgetAlertEvaluationDto>()
            );
        }

        var linesQuery = _context.Set<FinancialBudgetLine>()
            .Where(l => l.RevisionId == revision.Id);

        if (request.Month.HasValue)
            linesQuery = linesQuery.Where(l => l.Month == request.Month.Value);

        if (request.AccountId.HasValue)
            linesQuery = linesQuery.Where(l => l.AccountId == request.AccountId.Value);

        if (request.CostCenterId.HasValue)
            linesQuery = linesQuery.Where(l => l.CostCenterId == request.CostCenterId.Value);

        var budgetedAmount = await linesQuery.SumAsync(l => (decimal?)l.BudgetedAmount, cancellationToken) ?? 0m;

        // Identificar as naturezas distintas presentes nas linhas orçamentárias da revisão
        var distinctNatures = await _context.Set<FinancialBudgetLine>()
            .Where(l => l.RevisionId == revision.Id)
            .Select(l => l.Nature)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (distinctNatures.Count == 0)
        {
            distinctNatures.Add(BudgetNature.EXPENSE);
        }

        decimal accruedAmount = 0m;
        decimal cashAmount = 0m;
        decimal openCommitmentsAmount = 0m;

        foreach (var nature in distinctNatures)
        {
            accruedAmount += await CalculateAccruedAsync(request.TenantId, request.BranchId, request.FiscalYear, request.Month, nature, request.AccountId, request.CostCenterId, cancellationToken);
            cashAmount += await CalculateCashActualAsync(request.TenantId, request.BranchId, request.FiscalYear, request.Month, nature, request.AccountId, request.CostCenterId, cancellationToken);
            openCommitmentsAmount += await CalculateOpenCommitmentsAsync(request.TenantId, request.BranchId, request.FiscalYear, request.Month, nature, request.AccountId, request.CostCenterId, cancellationToken);
        }

        var availableBalance = CalculateAvailableBudget(budgetedAmount, accruedAmount, openCommitmentsAmount);

        int elapsedMonths = request.Month ?? Math.Max(1, DateTime.UtcNow.Month);
        var forecastAmount = CalculateForecast(budgetedAmount, accruedAmount, openCommitmentsAmount, elapsedMonths);

        decimal comparisonActual = request.Basis == EvaluationBasis.CASH ? cashAmount : accruedAmount;
        var alerts = await EvaluateAlertsAsync(request.TenantId, request.BranchId, request.FiscalYear, budgetedAmount, comparisonActual, cancellationToken);

        return new BudgetActualCalculationResultDto(
            request.TenantId, request.BranchId, request.FiscalYear, request.Month,
            revision.Id, revision.RevisionNumber,
            budgetedAmount, accruedAmount, cashAmount, openCommitmentsAmount,
            availableBalance, forecastAmount, "TREND_RUN_RATE", "Accrued + Open Commitments Projected",
            request.Basis, alerts
        );
    }
}
