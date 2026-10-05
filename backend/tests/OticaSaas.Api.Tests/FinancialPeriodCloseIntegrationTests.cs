using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.FinancialPeriod;
using OticaSaas.Application.Services.Reports;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialPeriodCloseIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialPeriodCloseIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task PeriodClose_FullLifecycle_PreCheckCloseLockAndReopen()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var reportingService = new FinancialReportingHubService(context);
        var periodService = new FinancialPeriodCloseService(context, reportingService, NullLogger<FinancialPeriodCloseService>.Instance);
        var guard = new FinancialPeriodLockGuard(context, NullLogger<FinancialPeriodLockGuard>.Instance);

        int year = 2026;
        int month = 7;

        // 1. Initial Status Check
        var status1 = await periodService.GetPeriodStatusAsync(tenantId, branchId, year, month);
        Assert.Equal(FinancialPeriodStatus.OPEN, status1.Status);
        Assert.Equal(1, status1.RevisionNumber);

        // 2. Run Pre-Check
        var preCheck = await periodService.RunPreCheckAsync(tenantId, branchId, year, month, "user_manager");
        Assert.NotNull(preCheck);
        Assert.True(preCheck.Items.Count >= 6);

        // 3. Acknowledge Warnings if any
        foreach (var item in preCheck.Items)
        {
            if (item.Category == FinancialValidationCategory.WARNING && item.State == FinancialValidationState.PENDING)
            {
                await periodService.AcknowledgeWarningAsync(item.Id, "Inadimplência dentro do limite operacional aceito", "user_manager");
            }
        }

        // 4. Efetivar Fechamento
        var snapshot = await periodService.ClosePeriodAsync(preCheck.PeriodCloseId, "user_manager");
        Assert.NotNull(snapshot);
        Assert.Equal(1, snapshot.SnapshotVersion);
        Assert.NotEmpty(snapshot.DataHash);
        Assert.Contains("AGING_RECEIVABLES", snapshot.ReportsArchiveJson);

        // Verify status changed to CLOSED
        var statusClosed = await periodService.GetPeriodStatusAsync(tenantId, branchId, year, month);
        Assert.Equal(FinancialPeriodStatus.CLOSED, statusClosed.Status);

        // 5. Test Lock Guard Retroactive Mutation Block
        var lockedEx = await Assert.ThrowsAsync<FinancialPeriodLockedException>(() =>
            guard.ValidateCanMutateAsync(tenantId, branchId, new DateOnly(2026, 7, 15), "CREATE_RECEIVABLE", "REC-777"));

        Assert.Equal(month, lockedEx.Month);
        Assert.Equal(year, lockedEx.Year);

        // Verify Audit Log of blocked mutation
        var blockedLog = await context.FinancialPeriodLogs.FirstOrDefaultAsync(l => l.PeriodCloseId == preCheck.PeriodCloseId && l.Action == "MUTATION_BLOCKED");
        Assert.NotNull(blockedLog);

        // 6. Test Reopening under Alçada
        var statusReopened = await periodService.ReopenPeriodAsync(preCheck.PeriodCloseId, "Ajuste emergencial autorizado pela diretoria", "user_director");
        Assert.Equal(FinancialPeriodStatus.REOPENED, statusReopened.Status);
        Assert.Equal(2, statusReopened.RevisionNumber);
        Assert.Equal("Ajuste emergencial autorizado pela diretoria", statusReopened.ReopenReason);

        // Verify mutation allowed after reopening
        await guard.ValidateCanMutateAsync(tenantId, branchId, new DateOnly(2026, 7, 15), "CREATE_RECEIVABLE", "REC-777");
    }
}
