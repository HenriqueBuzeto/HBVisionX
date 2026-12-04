using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.SalesGoals.Commands;
using OticaSaas.Application.Modules.SalesGoals.Handlers;
using OticaSaas.Application.Modules.SalesGoals.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests;

public class SalesGoalUnitAndFlowTests
{
    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"SalesGoalTests_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetSalesGoalsList_ShouldIsolateTenants_AndCalculateAccurateKpis()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var seller1 = Guid.NewGuid();

        context.SalesGoals.AddRange(
            new SalesGoal
            {
                Id = Guid.NewGuid(),
                TenantId = tenantA,
                BranchId = branchA,
                SellerId = seller1,
                CompetencyPeriod = "2026-11",
                TargetAmount = 50000m,
                RealizedAmount = 40000m,
                Status = "ACTIVE"
            },
            new SalesGoal
            {
                Id = Guid.NewGuid(),
                TenantId = tenantA,
                BranchId = branchA,
                SellerId = null, // Branch goal
                CompetencyPeriod = "2026-11",
                TargetAmount = 100000m,
                RealizedAmount = 110000m, // Achieved / Superada
                Status = "ACTIVE"
            },
            new SalesGoal
            {
                Id = Guid.NewGuid(),
                TenantId = tenantB, // Other tenant
                BranchId = Guid.NewGuid(),
                CompetencyPeriod = "2026-11",
                TargetAmount = 300000m,
                RealizedAmount = 200000m,
                Status = "ACTIVE"
            }
        );
        await context.SaveChangesAsync();

        var handler = new SalesGoalQueriesHandler(context);

        // Act
        var result = await handler.Handle(new GetSalesGoalsListQuery
        {
            TenantId = tenantA,
            CompetencyPeriod = "2026-11"
        }, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Kpis.TotalGoalsCount.Should().Be(2);
        result.Kpis.TotalTargetAmount.Should().Be(150000m);
        result.Kpis.TotalRealizedAmount.Should().Be(150000m);
        result.Kpis.OverallAchievedPercentage.Should().Be(100m);
        result.Kpis.AchievedGoalsCount.Should().Be(1); // Only the 110k/100k achieved
    }

    [Fact]
    public async Task UpdateSalesGoalProgress_ShouldIncrementOnSale_AndDecrementOnReturn()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var goal = new SalesGoal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            CompetencyPeriod = "2026-11",
            TargetAmount = 20000m,
            RealizedAmount = 5000m,
            Status = "ACTIVE"
        };
        context.SalesGoals.Add(goal);
        await context.SaveChangesAsync();

        var handler = new UpdateSalesGoalProgressCommandHandler(context);

        // Act 1: Sale Completed (+3000m)
        var saleId = Guid.NewGuid();
        await handler.Handle(new UpdateSalesGoalProgressCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            SellerUserId = sellerId,
            CompetencyPeriod = "2026-11",
            DeltaAmount = 3000m,
            SourceSaleId = saleId,
            Reason = "Venda Concluída",
            IdempotencyKey = $"SALE_{saleId}"
        }, CancellationToken.None);

        // Assert 1
        var updated1 = await context.SalesGoals.FindAsync(goal.Id);
        updated1!.RealizedAmount.Should().Be(8000m);

        // Act 2: Return Processed (-1500m)
        var returnId = Guid.NewGuid();
        await handler.Handle(new UpdateSalesGoalProgressCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            SellerUserId = sellerId,
            CompetencyPeriod = "2026-11",
            DeltaAmount = -1500m,
            SourceReturnId = returnId,
            Reason = "Estorno por Devolução",
            IdempotencyKey = $"RETURN_{returnId}"
        }, CancellationToken.None);

        // Assert 2
        var updated2 = await context.SalesGoals.FindAsync(goal.Id);
        updated2!.RealizedAmount.Should().Be(6500m);

        var logs = await context.SalesGoalEventLogs.Where(l => l.SalesGoalId == goal.Id).ToListAsync();
        logs.Should().HaveCount(2);
        logs.Should().Contain(l => l.EventType == "REALIZED_INCREASED" && l.NewRealized == 8000m);
        logs.Should().Contain(l => l.EventType == "REALIZED_DECREASED" && l.NewRealized == 6500m);
    }

    [Fact]
    public async Task UpdateSalesGoalProgress_ShouldBeIdempotent_OnDuplicateKey()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var goal = new SalesGoal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            CompetencyPeriod = "2026-11",
            TargetAmount = 10000m,
            RealizedAmount = 1000m,
            Status = "ACTIVE"
        };
        context.SalesGoals.Add(goal);
        await context.SaveChangesAsync();

        var handler = new UpdateSalesGoalProgressCommandHandler(context);
        var cmd = new UpdateSalesGoalProgressCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            SellerUserId = sellerId,
            CompetencyPeriod = "2026-11",
            DeltaAmount = 2000m,
            Reason = "Venda Concluída",
            IdempotencyKey = "IDEMPOTENT_SALE_456"
        };

        // Act - Call twice with same key
        await handler.Handle(cmd, CancellationToken.None);
        await handler.Handle(cmd, CancellationToken.None);

        // Assert - RealizedAmount only increased once
        var updated = await context.SalesGoals.FindAsync(goal.Id);
        updated!.RealizedAmount.Should().Be(3000m);

        var logs = await context.SalesGoalEventLogs.Where(l => l.SalesGoalId == goal.Id).ToListAsync();
        logs.Should().HaveCount(1);
    }
}

