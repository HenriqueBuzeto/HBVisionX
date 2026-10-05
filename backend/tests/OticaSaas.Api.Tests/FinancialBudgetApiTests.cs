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

public class FinancialBudgetApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task ActivateRevision_WithoutApprovedStatus_ThrowsInvalidOperationException()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var revisionId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = budgetId,
                TenantId = tenantId,
                FiscalYear = 2026,
                Title = "Orçamento Teste Governança"
            };

            var revision = new FinancialBudgetRevision
            {
                Id = revisionId,
                TenantId = tenantId,
                BudgetId = budgetId,
                RevisionNumber = 2,
                Status = BudgetStatus.SUBMITTED,
                IsActive = false
            };

            var approvalRequest = new FinancialApprovalRequest
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OperationType = ApprovalOperationType.BUDGET_REVISION_ACTIVATION,
                SourceEntityType = "FinancialBudgetRevision",
                SourceEntityId = revisionId.ToString(),
                Status = FinancialApprovalRequestStatus.PENDING // PENDING e NÃO APPROVED
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.Add(revision);
            db.FinancialApprovalRequests.Add(approvalRequest);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var executor = new ActivateBudgetRevisionApprovalExecutor(db, NullLogger<ActivateBudgetRevisionApprovalExecutor>.Instance);
            var req = await db.FinancialApprovalRequests.FirstAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await executor.ExecuteAsync(req);
            });
        }
    }

    [Fact]
    public async Task ActivateRevision_WhenApproved_ExecutesAtomicSwitchAndSupersedesOldActive()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var oldRevisionId = Guid.NewGuid();
        var newRevisionId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var budget = new FinancialBudget
            {
                Id = budgetId,
                TenantId = tenantId,
                FiscalYear = 2026,
                Title = "Orçamento Teste Ativação Atômica",
                Status = BudgetStatus.ACTIVE
            };

            var oldActiveRev = new FinancialBudgetRevision
            {
                Id = oldRevisionId,
                TenantId = tenantId,
                BudgetId = budgetId,
                RevisionNumber = 1,
                Status = BudgetStatus.ACTIVE,
                IsActive = true
            };

            var newRev = new FinancialBudgetRevision
            {
                Id = newRevisionId,
                TenantId = tenantId,
                BudgetId = budgetId,
                RevisionNumber = 2,
                Status = BudgetStatus.APPROVED,
                IsActive = false
            };

            var approvalRequest = new FinancialApprovalRequest
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OperationType = ApprovalOperationType.BUDGET_REVISION_ACTIVATION,
                SourceEntityType = "FinancialBudgetRevision",
                SourceEntityId = newRevisionId.ToString(),
                Status = FinancialApprovalRequestStatus.APPROVED
            };

            db.FinancialBudgets.Add(budget);
            db.FinancialBudgetRevisions.AddRange(oldActiveRev, newRev);
            db.FinancialApprovalRequests.Add(approvalRequest);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var executor = new ActivateBudgetRevisionApprovalExecutor(db, NullLogger<ActivateBudgetRevisionApprovalExecutor>.Instance);
            var req = await db.FinancialApprovalRequests.FirstAsync();

            await executor.ExecuteAsync(req);
        }

        using (var db = CreateDbContext(dbName))
        {
            var oldRev = await db.FinancialBudgetRevisions.FindAsync(oldRevisionId);
            var newRev = await db.FinancialBudgetRevisions.FindAsync(newRevisionId);

            Assert.NotNull(oldRev);
            Assert.False(oldRev.IsActive);
            Assert.Equal(BudgetStatus.SUPERSEDED, oldRev.Status);

            Assert.NotNull(newRev);
            Assert.True(newRev.IsActive);
            Assert.Equal(BudgetStatus.ACTIVE, newRev.Status);
            Assert.NotNull(newRev.ApprovedAt);
        }
    }
}
