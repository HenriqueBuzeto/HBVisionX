using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialBudgetDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<OticaSaas.Infrastructure.Persistence.AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CanPersistBudgetAndRevisionsWithLinesAndAlertPolicies()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = 2026,
                Title = "Orçamento Operacional Filial Centro 2026",
                Status = BudgetStatus.ACTIVE
            };

            var revision = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Title = "Revisão Inicial Aprovada",
                Status = BudgetStatus.APPROVED,
                IsActive = true,
                CreatedByUserId = Guid.NewGuid()
            };

            var line1 = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = revision.Id,
                Month = 1,
                Nature = BudgetNature.EXPENSE,
                BudgetedAmount = 15000.00m,
                Notes = "Despesas Operacionais Janeiro"
            };

            var line2 = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = revision.Id,
                Month = 2,
                Nature = BudgetNature.REVENUE,
                BudgetedAmount = 50000.00m,
                Notes = "Meta de Vendas Fevereiro"
            };

            var policy = new BudgetAlertPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                EvaluationBasis = EvaluationBasis.COMMITTED_PLUS_ACCRUED,
                ThresholdPercentage = 100.0m,
                Severity = AlertSeverity.WARNING,
                Direction = AlertDirection.OVER_BUDGET
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(revision);
            db.FinancialBudgetLines.AddRange(line1, line2);
            db.BudgetAlertPolicies.Add(policy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var budget = await db.FinancialBudgets
                .Include(b => b.Revisions)
                    .ThenInclude(r => r.Lines)
                .Include(b => b.AlertPolicies)
                .FirstOrDefaultAsync(b => b.TenantId == tenantId);

            Assert.NotNull(budget);
            Assert.Equal("Orçamento Operacional Filial Centro 2026", budget.Title);
            Assert.Single(budget.Revisions);

            var activeRev = budget.Revisions.First();
            Assert.True(activeRev.IsActive);
            Assert.Equal(2, activeRev.Lines.Count);
            Assert.Equal(15000.00m, activeRev.Lines.First(l => l.Month == 1).BudgetedAmount);
            Assert.Equal(BudgetNature.REVENUE, activeRev.Lines.First(l => l.Month == 2).Nature);

            Assert.Single(budget.AlertPolicies);
            Assert.Equal(AlertDirection.OVER_BUDGET, budget.AlertPolicies.First().Direction);
        }
    }

    [Fact]
    public async Task CorporateBudgetHasNullBranchIdSemantics()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var corporateBudget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = null, // Corporativo Consolidado
                FiscalYear = 2026,
                Title = "Orçamento Corporativo Consolidado 2026",
                Status = BudgetStatus.ACTIVE
            };

            db.FinancialBudgets.Add(corporateBudget);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var fetched = await db.FinancialBudgets.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.BranchId == null);
            Assert.NotNull(fetched);
            Assert.Null(fetched.BranchId);
            Assert.Equal("Orçamento Corporativo Consolidado 2026", fetched.Title);
        }
    }

    [Fact]
    public async Task LinesBelongStrictlyToRevisionIdNotLogicalBudget()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                FiscalYear = 2026,
                Title = "Orçamento com Múltiplas Revisões"
            };

            var rev1 = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.SUPERSEDED,
                IsActive = false
            };

            var lineRev1 = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev1.Id,
                Month = 1,
                BudgetedAmount = 10000.00m
            };

            var rev2 = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 2,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var lineRev2 = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev2.Id,
                Month = 1,
                BudgetedAmount = 12000.00m
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.AddRange(rev1, rev2);
            db.FinancialBudgetLines.AddRange(lineRev1, lineRev2);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var rev1Lines = await db.FinancialBudgetLines.Where(l => l.Revision.RevisionNumber == 1).ToListAsync();
            var rev2Lines = await db.FinancialBudgetLines.Where(l => l.Revision.RevisionNumber == 2).ToListAsync();

            Assert.Single(rev1Lines);
            Assert.Equal(10000.00m, rev1Lines.First().BudgetedAmount);

            Assert.Single(rev2Lines);
            Assert.Equal(12000.00m, rev2Lines.First().BudgetedAmount);
        }
    }
}
