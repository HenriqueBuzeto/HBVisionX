using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.FinancialPeriod;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialPeriodLockGuardTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialPeriodLockGuardTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task LockGuard_AllowsMutation_WhenPeriodIsOpenOrNotCreated()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var guard = new FinancialPeriodLockGuard(context, NullLogger<FinancialPeriodLockGuard>.Instance);
        var date = new DateOnly(2026, 8, 15);

        // Should not throw when no record exists
        await guard.ValidateCanMutateAsync(tenantId, branchId, date, "CREATE_RECEIVABLE", "REC-001");

        // Create OPEN period
        var period = new FinancialPeriodClose
        {
            TenantId = tenantId,
            BranchId = branchId,
            Year = 2026,
            Month = 8,
            Status = FinancialPeriodStatus.OPEN
        };
        context.FinancialPeriodCloses.Add(period);
        await context.SaveChangesAsync();

        // Should not throw when period is OPEN
        await guard.ValidateCanMutateAsync(tenantId, branchId, date, "CREATE_RECEIVABLE", "REC-002");
    }

    [Fact]
    public async Task LockGuard_ThrowsLockedExceptionAndAppendsLog_WhenPeriodIsClosed()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var guard = new FinancialPeriodLockGuard(context, NullLogger<FinancialPeriodLockGuard>.Instance);
        var date = new DateOnly(2026, 8, 15);

        // Create CLOSED period
        var period = new FinancialPeriodClose
        {
            TenantId = tenantId,
            BranchId = branchId,
            Year = 2026,
            Month = 8,
            Status = FinancialPeriodStatus.CLOSED
        };
        context.FinancialPeriodCloses.Add(period);
        await context.SaveChangesAsync();

        // Must throw FinancialPeriodLockedException
        var ex = await Assert.ThrowsAsync<FinancialPeriodLockedException>(() =>
            guard.ValidateCanMutateAsync(tenantId, branchId, date, "UPDATE_SALE", "VEN-999"));

        Assert.Equal(tenantId, ex.TenantId);
        Assert.Equal(branchId, ex.BranchId);
        Assert.Equal(2026, ex.Year);
        Assert.Equal(8, ex.Month);

        // Verify Audit Log persisted
        var log = await context.FinancialPeriodLogs.FirstOrDefaultAsync(l => l.PeriodCloseId == period.Id);
        Assert.NotNull(log);
        Assert.Equal("MUTATION_BLOCKED", log.Action);
        Assert.Contains("VEN-999", log.DetailsJson);
    }
}
