using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Forecast;

public class ForecastBaselineProvider : IForecastBaselineProvider
{
    private readonly AppDbContext _context;
    private readonly IBudgetActualSourceResolver _sourceResolver;

    public ForecastBaselineProvider(AppDbContext context, IBudgetActualSourceResolver sourceResolver)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _sourceResolver = sourceResolver ?? throw new ArgumentNullException(nameof(sourceResolver));
    }

    public async Task<ForecastBaselineSnapshotDto> ResolveBaselineSnapshotAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        CancellationToken cancellationToken = default)
    {
        // 1. Revisão Ativa de Budget
        var activeBudgetRev = await _context.Set<FinancialBudgetRevision>()
            .Include(r => r.Budget)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.IsActive && r.Budget!.FiscalYear == fiscalYear && (branchId.HasValue ? r.Budget.BranchId == branchId.Value : r.Budget.BranchId == null), cancellationToken);

        // 2. Cutoff DRE e Caixa oficiais
        decimal baseAccruedRev = await _sourceResolver.CalculateAccruedAsync(tenantId, branchId, fiscalYear, null, BudgetNature.REVENUE, null, null, cancellationToken);
        decimal baseAccruedExp = await _sourceResolver.CalculateAccruedAsync(tenantId, branchId, fiscalYear, null, BudgetNature.EXPENSE, null, null, cancellationToken);
        decimal baseCashIn = await _sourceResolver.CalculateCashActualAsync(tenantId, branchId, fiscalYear, null, BudgetNature.REVENUE, null, null, cancellationToken);
        decimal baseCashOut = await _sourceResolver.CalculateCashActualAsync(tenantId, branchId, fiscalYear, null, BudgetNature.EXPENSE, null, null, cancellationToken);

        // 3. Agenda Consolidada de Cartões e Adquirentes (CardSettlementExpected)
        var cardSettlementQuery = _context.Set<CardSettlementExpected>()
            .Where(c => c.TenantId == tenantId && c.ExpectedDueDate.Year == fiscalYear && (c.Status == CardSettlementStatus.EXPECTED || c.Status == CardSettlementStatus.SETTLED));

        if (branchId.HasValue)
            cardSettlementQuery = cardSettlementQuery.Where(c => c.BranchId == branchId.Value);

        var cardSettlements = await cardSettlementQuery.ToListAsync(cancellationToken);
        decimal expectedCardInflow = cardSettlements.Sum(c => c.ExpectedNetAmount);

        // 4. Geração do SHA-256 Completo de 64 caracteres
        var cutoffAt = DateTimeOffset.UtcNow;
        var rawString = $"TENANT:{tenantId}|BRANCH:{branchId}|YEAR:{fiscalYear}|BUDGET_REV:{activeBudgetRev?.Id}|DRE_REV:{baseAccruedRev}|DRE_EXP:{baseAccruedExp}|CASH_IN:{baseCashIn}|CARD_IN:{expectedCardInflow}|CUTOFF:{cutoffAt:O}";
        
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawString));
        string fullSha256Hash = Convert.ToHexString(bytes).ToLowerInvariant();

        return new ForecastBaselineSnapshotDto(
            tenantId,
            branchId,
            fiscalYear,
            activeBudgetRev?.Id,
            activeBudgetRev?.RevisionNumber,
            baseAccruedRev,
            baseAccruedExp,
            baseCashIn,
            baseCashOut,
            expectedCardInflow,
            fullSha256Hash,
            cutoffAt
        );
    }
}
