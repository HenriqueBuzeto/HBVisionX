using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Budget;

public class BudgetActualSourceResolver : IBudgetActualSourceResolver
{
    private readonly AppDbContext _context;
    private readonly AccrualDreService? _dreService;
    private readonly CashFlowConsolidatedService? _cashFlowService;

    public BudgetActualSourceResolver(
        AppDbContext context,
        AccrualDreService? dreService = null,
        CashFlowConsolidatedService? cashFlowService = null)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _dreService = dreService;
        _cashFlowService = cashFlowService;
    }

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
        if (_dreService != null && month.HasValue)
        {
            var filter = new AccrualDreFilter(
                TenantId: tenantId,
                BranchId: branchId,
                Year: fiscalYear,
                Month: month.Value,
                IncludeAllBranches: !branchId.HasValue,
                CostCenterId: costCenterId
            );
            var dreStatement = await _dreService.GetAccrualStatementAsync(filter, cancellationToken);
            if (nature == BudgetNature.REVENUE || nature == BudgetNature.CASH_IN)
            {
                return dreStatement.GrossRevenueAmount;
            }
            else
            {
                return dreStatement.OperatingExpensesAmount + dreStatement.CpvAmount;
            }
        }

        // Fallback or Direct Query when DRE service is not available (e.g. unit testing context)
        DateOnly startDate = month.HasValue ? new DateOnly(fiscalYear, month.Value, 1) : new DateOnly(fiscalYear, 1, 1);
        DateOnly endDate = month.HasValue ? new DateOnly(fiscalYear, month.Value, DateTime.DaysInMonth(fiscalYear, month.Value)) : new DateOnly(fiscalYear, 12, 31);

        if (nature == BudgetNature.REVENUE || nature == BudgetNature.CASH_IN)
        {
            var receivablesQuery = _context.Set<FinancialReceivable>()
                .Where(r => r.TenantId == tenantId && r.Status != "CANCELED");

            if (branchId.HasValue)
                receivablesQuery = receivablesQuery.Where(r => r.BranchId == branchId.Value);

            var receivables = await receivablesQuery.ToListAsync(cancellationToken);
            return receivables
                .Where(r => r.IssueDate >= startDate && r.IssueDate <= endDate)
                .Sum(r => r.OriginalAmount > 0 ? r.OriginalAmount : r.Amount);
        }
        else
        {
            var payablesQuery = _context.Set<FinancialPayable>()
                .Where(p => p.TenantId == tenantId && p.Status != "CANCELED");

            if (branchId.HasValue)
                payablesQuery = payablesQuery.Where(p => p.BranchId == branchId.Value);

            var payables = await payablesQuery.ToListAsync(cancellationToken);
            return payables
                .Where(p => {
                    var compDate = p.CompetenceDate != default(DateOnly) ? p.CompetenceDate : p.DueDate;
                    return compDate >= startDate && compDate <= endDate;
                })
                .Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);
        }
    }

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
        if (_cashFlowService != null && branchId.HasValue && month.HasValue)
        {
            var startDate = new DateOnly(fiscalYear, month.Value, 1);
            var endDate = new DateOnly(fiscalYear, month.Value, DateTime.DaysInMonth(fiscalYear, month.Value));
            var filter = new CashFlowFilter(
                TenantId: tenantId,
                BranchId: branchId.Value,
                StartDate: startDate,
                EndDate: endDate,
                AccountId: accountId
            );
            var cashSummary = await _cashFlowService.GetConsolidatedAsync(filter, cancellationToken);
            if (nature == BudgetNature.REVENUE || nature == BudgetNature.CASH_IN)
            {
                return cashSummary.Summary.RealizedInflows;
            }
            else
            {
                return cashSummary.Summary.RealizedOutflows;
            }
        }

        DateTimeOffset startDateOffset = month.HasValue ? new DateTimeOffset(new DateTime(fiscalYear, month.Value, 1), TimeSpan.Zero) : new DateTimeOffset(new DateTime(fiscalYear, 1, 1), TimeSpan.Zero);
        DateTimeOffset endDateOffset = month.HasValue ? new DateTimeOffset(new DateTime(fiscalYear, month.Value, DateTime.DaysInMonth(fiscalYear, month.Value), 23, 59, 59), TimeSpan.Zero) : new DateTimeOffset(new DateTime(fiscalYear, 12, 31, 23, 59, 59), TimeSpan.Zero);

        if (nature == BudgetNature.REVENUE || nature == BudgetNature.CASH_IN)
        {
            var paymentsQuery = _context.Set<FinancialReceivablePayment>()
                .Include(p => p.FinancialReceivable)
                .Where(p => p.TenantId == tenantId && p.PaidAt >= startDateOffset && p.PaidAt <= endDateOffset && p.FinancialReceivable!.Status != "CANCELED");

            if (branchId.HasValue)
                paymentsQuery = paymentsQuery.Where(p => p.BranchId == branchId.Value);

            var payments = await paymentsQuery.ToListAsync(cancellationToken);
            return payments.Sum(p => p.Amount);
        }
        else
        {
            var paymentsQuery = _context.Set<FinancialPayablePayment>()
                .Include(p => p.FinancialPayable)
                .Where(p => p.TenantId == tenantId && p.PaidAt >= startDateOffset && p.PaidAt <= endDateOffset && p.FinancialPayable!.Status != "CANCELED");

            if (branchId.HasValue)
                paymentsQuery = paymentsQuery.Where(p => p.BranchId == branchId.Value);

            var payments = await paymentsQuery.ToListAsync(cancellationToken);
            return payments.Sum(p => p.Amount);
        }
    }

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
        DateOnly startDate = month.HasValue ? new DateOnly(fiscalYear, month.Value, 1) : new DateOnly(fiscalYear, 1, 1);
        DateOnly endDate = month.HasValue ? new DateOnly(fiscalYear, month.Value, DateTime.DaysInMonth(fiscalYear, month.Value)) : new DateOnly(fiscalYear, 12, 31);

        if (nature == BudgetNature.REVENUE || nature == BudgetNature.CASH_IN)
        {
            var openReceivablesQuery = _context.Set<FinancialReceivable>()
                .Where(r => r.TenantId == tenantId && (r.Status == "OPEN" || r.Status == "PARTIALLY_PAID"));

            if (branchId.HasValue)
                openReceivablesQuery = openReceivablesQuery.Where(r => r.BranchId == branchId.Value);

            var openReceivables = await openReceivablesQuery.ToListAsync(cancellationToken);
            decimal pendingCommitment = 0m;
            foreach (var r in openReceivables)
            {
                var baseAmount = r.OriginalAmount > 0 ? r.OriginalAmount : r.Amount;
                var netUnaccruedAmount = Math.Max(0m, baseAmount - r.PaidAmount);
                bool accruedInSelectedPeriod = (r.IssueDate >= startDate && r.IssueDate <= endDate);

                if (!accruedInSelectedPeriod && r.DueDate >= startDate && r.DueDate <= endDate)
                {
                    pendingCommitment += netUnaccruedAmount;
                }
            }
            return pendingCommitment;
        }
        else
        {
            var openPayablesQuery = _context.Set<FinancialPayable>()
                .Where(p => p.TenantId == tenantId && (p.Status == "OPEN" || p.Status == "PARTIALLY_PAID"));

            if (branchId.HasValue)
                openPayablesQuery = openPayablesQuery.Where(p => p.BranchId == branchId.Value);

            var openPayables = await openPayablesQuery.ToListAsync(cancellationToken);
            decimal pendingCommitment = 0m;
            foreach (var p in openPayables)
            {
                var baseAmount = p.Amount > 0 ? p.Amount : p.OriginalAmount;
                var netUnaccruedAmount = Math.Max(0m, baseAmount - p.PaidAmount);
                var compDate = (p.CompetenceDate != default(DateOnly)) ? p.CompetenceDate : p.DueDate;
                bool accruedInSelectedPeriod = (compDate >= startDate && compDate <= endDate);

                if (!accruedInSelectedPeriod && p.DueDate >= startDate && p.DueDate <= endDate)
                {
                    pendingCommitment += netUnaccruedAmount;
                }
            }
            return pendingCommitment;
        }
    }
}
