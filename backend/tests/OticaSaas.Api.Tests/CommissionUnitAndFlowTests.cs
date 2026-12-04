using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.Commissions.Commands;
using OticaSaas.Application.Modules.Commissions.Handlers;
using OticaSaas.Application.Modules.Commissions.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CommissionUnitAndFlowTests
{
    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"CommissionTests_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetCommissionsList_ShouldIsolateTenants_AndCalculateGlobalKpis()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var seller1 = Guid.NewGuid();

        context.CommissionEntries.AddRange(
            new CommissionEntry
            {
                Id = Guid.NewGuid(),
                TenantId = tenantA,
                BranchId = branchA,
                SellerId = seller1,
                SaleId = Guid.NewGuid(),
                SaleItemId = Guid.NewGuid(),
                OriginalCommissionAmount = 100m,
                AdjustedAmount = 0m,
                NetCommissionAmount = 100m,
                Status = "PENDING",
                CompetencyPeriod = "2026-11"
            },
            new CommissionEntry
            {
                Id = Guid.NewGuid(),
                TenantId = tenantA,
                BranchId = branchA,
                SellerId = seller1,
                SaleId = Guid.NewGuid(),
                SaleItemId = Guid.NewGuid(),
                OriginalCommissionAmount = 150m,
                AdjustedAmount = 50m,
                NetCommissionAmount = 100m,
                Status = "APPROVED",
                CompetencyPeriod = "2026-11"
            },
            new CommissionEntry
            {
                Id = Guid.NewGuid(),
                TenantId = tenantB, // Other tenant
                BranchId = Guid.NewGuid(),
                SellerId = Guid.NewGuid(),
                SaleId = Guid.NewGuid(),
                SaleItemId = Guid.NewGuid(),
                OriginalCommissionAmount = 500m,
                AdjustedAmount = 0m,
                NetCommissionAmount = 500m,
                Status = "PENDING",
                CompetencyPeriod = "2026-11"
            }
        );
        await context.SaveChangesAsync();

        var handler = new CommissionQueriesHandler(context);

        // Act
        var result = await handler.Handle(new GetCommissionsListQuery
        {
            TenantId = tenantA,
            CompetencyPeriod = "2026-11"
        }, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items.Should().OnlyContain(i => i.BranchId == branchA);
        result.Kpis.TotalEarned.Should().Be(250m);
        result.Kpis.TotalAdjusted.Should().Be(50m);
        result.Kpis.TotalNetPayable.Should().Be(200m);
        result.Kpis.TotalPending.Should().Be(100m);
        result.Kpis.TotalApproved.Should().Be(100m);
    }

    [Fact]
    public async Task ReverseCommission_ShouldApplyProportionalAdjustment_AndPreventOverReversal()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var saleItemId = Guid.NewGuid();

        var entry = new CommissionEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = Guid.NewGuid(),
            SaleId = saleId,
            SaleItemId = saleItemId,
            OriginalCommissionAmount = 80m,
            AdjustedAmount = 0m,
            NetCommissionAmount = 80m,
            Status = "PENDING",
            CompetencyPeriod = "2026-11"
        };
        context.CommissionEntries.Add(entry);
        await context.SaveChangesAsync();

        var handler = new ReverseCommissionCommandHandler(context);

        // Act 1: First partial return of 30m
        await handler.Handle(new ReverseCommissionCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            OriginalSaleId = saleId,
            SaleItemId = saleItemId,
            AdjustmentType = "RETURN",
            ReversalAmount = 30m,
            IdempotencyKey = "REV_PARTIAL_1"
        }, CancellationToken.None);

        // Assert 1
        var updated1 = await context.CommissionEntries.FindAsync(entry.Id);
        updated1!.AdjustedAmount.Should().Be(30m);
        updated1.NetCommissionAmount.Should().Be(50m);

        // Act 2: Over-reversal attempt (requesting 100m reversal when only 50m remains)
        await handler.Handle(new ReverseCommissionCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            OriginalSaleId = saleId,
            SaleItemId = saleItemId,
            AdjustmentType = "RETURN",
            ReversalAmount = 100m,
            IdempotencyKey = "REV_OVER_2"
        }, CancellationToken.None);

        // Assert 2: Clamped to max reversible
        var updated2 = await context.CommissionEntries.FindAsync(entry.Id);
        updated2!.AdjustedAmount.Should().Be(80m);
        updated2.NetCommissionAmount.Should().Be(0m);
    }

    [Fact]
    public async Task ReverseCommission_ShouldBeIdempotent_OnDuplicateKey()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var saleItemId = Guid.NewGuid();

        var entry = new CommissionEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = Guid.NewGuid(),
            SaleId = saleId,
            SaleItemId = saleItemId,
            OriginalCommissionAmount = 100m,
            AdjustedAmount = 0m,
            NetCommissionAmount = 100m,
            Status = "PENDING",
            CompetencyPeriod = "2026-11"
        };
        context.CommissionEntries.Add(entry);
        await context.SaveChangesAsync();

        var handler = new ReverseCommissionCommandHandler(context);
        var cmd = new ReverseCommissionCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            OriginalSaleId = saleId,
            SaleItemId = saleItemId,
            AdjustmentType = "RETURN",
            ReversalAmount = 25m,
            IdempotencyKey = "IDEMPOTENT_KEY_123"
        };

        // Act - Call twice with same key
        await handler.Handle(cmd, CancellationToken.None);
        await handler.Handle(cmd, CancellationToken.None);

        // Assert - Adjusted amount only modified once
        var updated = await context.CommissionEntries.FindAsync(entry.Id);
        updated!.AdjustedAmount.Should().Be(25m);
        updated.NetCommissionAmount.Should().Be(75m);
        var adjustments = await context.CommissionAdjustments.ToListAsync();
        adjustments.Should().HaveCount(1);
    }

    [Fact]
    public async Task SettleCommissionBatch_ShouldMarkAsPaid_AndCreateSettlementRecord()
    {
        // Arrange
        using var context = CreateDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var entry1 = new CommissionEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            SaleId = Guid.NewGuid(),
            SaleItemId = Guid.NewGuid(),
            OriginalCommissionAmount = 120m,
            AdjustedAmount = 20m,
            NetCommissionAmount = 100m,
            Status = "APPROVED",
            CompetencyPeriod = "2026-11"
        };
        context.CommissionEntries.Add(entry1);
        await context.SaveChangesAsync();

        var batchHandler = new CommissionBatchActionHandlers(context);

        // Act
        var settlementId = await batchHandler.Handle(new SettleCommissionBatchCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            SellerId = sellerId,
            CompetencyPeriod = "2026-11",
            IdempotencyKey = "SETTLE_BATCH_001",
            PaymentReference = "COMPROVANTE-PIX-9988"
        }, CancellationToken.None);

        // Assert
        settlementId.Should().NotBeEmpty();
        var updatedEntry = await context.CommissionEntries.FindAsync(entry1.Id);
        updatedEntry!.Status.Should().Be("PAID");
        updatedEntry.PaidAmount.Should().Be(100m);

        var settlement = await context.CommissionSettlements.FindAsync(settlementId);
        settlement.Should().NotBeNull();
        settlement!.TotalAmount.Should().Be(100m);
        settlement.PaymentReference.Should().Be("COMPROVANTE-PIX-9988");
        settlement.Status.Should().Be("PAID");
    }
}

