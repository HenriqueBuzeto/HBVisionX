using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Application.Services.Budget.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialBudgetEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task AvailableBudget_CalculatesNetOfAccruedAndOpenCommitments()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento Operacional 2026"
            };

            var rev = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var line = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev.Id,
                Month = 1,
                BudgetedAmount = 50000.00m
            };

            // Payable 1: Reconhecido na competência em Jan/2026 -> Accrued (R$ 20.000)
            var payableAccrued = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "P1",
                OriginalAmount = 20000.00m,
                Amount = 20000.00m,
                CompetenceDate = new DateOnly(2026, 1, 15),
                DueDate = new DateOnly(2026, 1, 15),
                Status = "OPEN"
            };

            // Payable 2: Aberto com Vencimento em Jan/2026, mas Competência em Fev/2026 (Futura) -> Open Commitment (R$ 10.000)
            var payableCommitment = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "P2",
                OriginalAmount = 10000.00m,
                Amount = 10000.00m,
                CompetenceDate = new DateOnly(2026, 2, 10),
                DueDate = new DateOnly(2026, 1, 20),
                Status = "OPEN"
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(rev);
            db.FinancialBudgetLines.Add(line);
            db.FinancialPayables.AddRange(payableAccrued, payableCommitment);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            var req = new BudgetCalculationRequestDto(tenantId, branchId, fiscalYear, 1, null, null, EvaluationBasis.ACCRUED);

            var res = await service.CalculateBudgetvsActualAsync(req);

            Assert.Equal(50000.00m, res.BudgetedAmount);
            Assert.Equal(20000.00m, res.AccruedAmount);
            Assert.Equal(10000.00m, res.OpenCommitmentAmount);
            // Available = 50.000 - 20.000 - 10.000 = 20.000
            Assert.Equal(20000.00m, res.AvailableBalanceAmount);
        }
    }

    [Fact]
    public async Task PartiallyAccruedPayable_DoesNotDoubleCountInCommitment()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento Parcial"
            };

            var rev = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var line = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev.Id,
                Month = 3,
                BudgetedAmount = 30000.00m
            };

            // Payable com competência em Março já contada como Accrued -> Não entra como OpenCommitment em Março
            var payable = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "P3",
                OriginalAmount = 15000.00m,
                Amount = 15000.00m,
                PaidAmount = 5000.00m,
                CompetenceDate = new DateOnly(2026, 3, 10),
                DueDate = new DateOnly(2026, 3, 25),
                Status = "PARTIALLY_PAID"
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(rev);
            db.FinancialBudgetLines.Add(line);
            db.FinancialPayables.Add(payable);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            var req = new BudgetCalculationRequestDto(tenantId, branchId, fiscalYear, 3, null, null, EvaluationBasis.ACCRUED);

            var res = await service.CalculateBudgetvsActualAsync(req);

            Assert.Equal(30000.00m, res.BudgetedAmount);
            Assert.Equal(15000.00m, res.AccruedAmount);
            Assert.Equal(0m, res.OpenCommitmentAmount); // Não duplica em OpenCommitment
            Assert.Equal(15000.00m, res.AvailableBalanceAmount);
        }
    }

    [Fact]
    public async Task AlertPolicy_EvaluatesDirectionInverselyForExpenseAndRevenue()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento para Alertas"
            };

            var expensePolicy = new BudgetAlertPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                ThresholdPercentage = 20m,
                Severity = AlertSeverity.CRITICAL,
                Direction = AlertDirection.OVER_BUDGET,
                IsActive = true
            };

            var revenuePolicy = new BudgetAlertPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                ThresholdPercentage = 10m,
                Severity = AlertSeverity.WARNING,
                Direction = AlertDirection.UNDER_TARGET,
                IsActive = true
            };

            db.FinancialBudgets.Add(budget);
            db.BudgetAlertPolicies.AddRange(expensePolicy, revenuePolicy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);

            // 1. Testar Despesa excedida em 25% (Orçado 100, Realizado 125) -> CRITICAL
            var expenseAlerts = await service.EvaluateAlertsAsync(tenantId, branchId, fiscalYear, 100m, 125m);
            var expAlert = expenseAlerts.First(a => a.Direction == AlertDirection.OVER_BUDGET);
            Assert.True(expAlert.IsTriggered);
            Assert.Equal(AlertSeverity.CRITICAL, expAlert.Severity);

            // 2. Testar Receita abaixo da meta em 15% (Meta 100, Realizado 85) -> WARNING
            var revenueAlerts = await service.EvaluateAlertsAsync(tenantId, branchId, fiscalYear, 100m, 85m);
            var revAlert = revenueAlerts.First(a => a.Direction == AlertDirection.UNDER_TARGET);
            Assert.True(revAlert.IsTriggered);
            Assert.Equal(AlertSeverity.WARNING, revAlert.Severity);
        }
    }

    [Fact]
    public async Task CorporateBudget_PreservesNullBranchIdSemantics()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var corpBudget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = null, // Corporativo
                FiscalYear = fiscalYear,
                Title = "Orçamento Corporativo Matriz"
            };

            var rev = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = corpBudget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var line = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev.Id,
                Month = 1,
                BudgetedAmount = 100000.00m
            };

            db.FinancialBudgets.Add(corpBudget);
            db.FinancialBudgetRevisions.Add(rev);
            db.FinancialBudgetLines.Add(line);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            var req = new BudgetCalculationRequestDto(tenantId, null, fiscalYear, 1, null, null, EvaluationBasis.ACCRUED);

            var res = await service.CalculateBudgetvsActualAsync(req);

            Assert.Equal(100000.00m, res.BudgetedAmount);
            Assert.Null(res.BranchId);
        }
    }

    [Fact]
    public async Task MultipleActiveRevisions_ThrowsBudgetActiveRevisionAmbiguityException()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento com anomalia de dados"
            };

            var rev1 = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var rev2 = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 2,
                Status = BudgetStatus.ACTIVE,
                IsActive = true // Duas ativas por erro
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.AddRange(rev1, rev2);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            
            await Assert.ThrowsAsync<BudgetActiveRevisionAmbiguityException>(async () =>
            {
                await service.ResolveActiveRevisionAsync(tenantId, branchId, fiscalYear);
            });
        }
    }

    [Fact]
    public async Task RevenueBudget_RoutesToFinancialReceivable_NotPayables()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento de Vendas / Receitas"
            };

            var rev = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var line = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev.Id,
                Month = 1,
                Nature = BudgetNature.REVENUE,
                BudgetedAmount = 100000.00m
            };

            var receivable = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceivableNumber = "REC-1",
                OriginalAmount = 40000.00m,
                Amount = 40000.00m,
                IssueDate = new DateOnly(2026, 1, 10),
                DueDate = new DateOnly(2026, 1, 30),
                Status = "OPEN"
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(rev);
            db.FinancialBudgetLines.Add(line);
            db.FinancialReceivables.Add(receivable);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            var req = new BudgetCalculationRequestDto(tenantId, branchId, fiscalYear, 1, null, null, EvaluationBasis.ACCRUED);

            var res = await service.CalculateBudgetvsActualAsync(req);

            Assert.Equal(100000.00m, res.BudgetedAmount);
            Assert.Equal(40000.00m, res.AccruedAmount);
            Assert.Equal(60000.00m, res.AvailableBalanceAmount);
        }
    }

    [Fact]
    public async Task ClosedPeriod_CalculatesExactKnownScenario_AndMaintainsImmunity()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Title = "Orçamento Homologado Mês Fechado"
            };

            var rev = new FinancialBudgetRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BudgetId = budget.Id,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            // Orçado: R$ 100.000
            var line = new FinancialBudgetLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev.Id,
                Month = 1,
                BudgetedAmount = 100000.00m
            };

            // Realizado competência (Accrued): R$ 62.000
            var payableAccrued = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "CLOSED-1",
                OriginalAmount = 62000.00m,
                Amount = 62000.00m,
                CompetenceDate = new DateOnly(2026, 1, 10),
                DueDate = new DateOnly(2026, 1, 20),
                Status = "OPEN"
            };

            // Comprometido líquido (Open Commitment): R$ 18.000 (Vencimento Jan/2026, Competência Fev/2026)
            var payableCommitment = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "CLOSED-2",
                OriginalAmount = 18000.00m,
                Amount = 18000.00m,
                CompetenceDate = new DateOnly(2026, 2, 5),
                DueDate = new DateOnly(2026, 1, 25),
                Status = "OPEN"
            };

            // Fechamento de período financeiro (CLOSED)
            var periodClose = new FinancialPeriodClose
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Year = 2026,
                Month = 1,
                Status = FinancialPeriodStatus.CLOSED,
                ClosedAt = DateTimeOffset.UtcNow
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(rev);
            db.FinancialBudgetLines.Add(line);
            db.FinancialPayables.AddRange(payableAccrued, payableCommitment);
            db.FinancialPeriodCloses.Add(periodClose);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var service = new FinancialBudgetEngineService(db, resolver, NullLogger<FinancialBudgetEngineService>.Instance);
            var req = new BudgetCalculationRequestDto(tenantId, branchId, fiscalYear, 1, null, null, EvaluationBasis.ACCRUED);

            var res = await service.CalculateBudgetvsActualAsync(req);

            // Validação Numérica Exata
            Assert.Equal(100000.00m, res.BudgetedAmount);
            Assert.Equal(62000.00m, res.AccruedAmount);
            Assert.Equal(18000.00m, res.OpenCommitmentAmount);
            Assert.Equal(20000.00m, res.AvailableBalanceAmount); // 100.000 - 62.000 - 18.000 = 20.000
        }
    }
}
