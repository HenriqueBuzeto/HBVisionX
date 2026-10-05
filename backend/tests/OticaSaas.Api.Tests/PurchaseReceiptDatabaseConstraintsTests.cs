using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReceiptDatabaseConstraintsTests
{
    private readonly PostgresTestBase _fixture;

    public PurchaseReceiptDatabaseConstraintsTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task StockLocationBalance_EnforcesCheckConstraints()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.Empty; // Use default seeded warehouse
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        // 1. Check ck_stock_location_balance_physical_qty (physical_qty >= 0)
        var invalidBalance1 = new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = -5,
            BlockedQty = 0
        };

        context.StockLocationBalances.Add(invalidBalance1);
        Func<Task> action1 = async () => await context.SaveChangesAsync();
        (await action1.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be("23514"); // check_violation

        // Clean track state
        context.Entry(invalidBalance1).State = EntityState.Detached;

        // 2. Check ck_stock_location_balance_blocked_physical (blocked_qty <= physical_qty)
        var invalidBalance2 = new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 5,
            BlockedQty = 10
        };

        context.StockLocationBalances.Add(invalidBalance2);
        Func<Task> action2 = async () => await context.SaveChangesAsync();
        (await action2.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be("23514"); // check_violation
    }

    [Fact]
    public async Task StockLocationBalance_EnforcesUniqueIndexes()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.Empty; // Use default seeded warehouse
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        // 1. Insert first with ProductVariantId = null
        var balance1 = new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 10,
            BlockedQty = 0
        };
        context.StockLocationBalances.Add(balance1);
        await context.SaveChangesAsync();

        // 2. Insert second with same keys and ProductVariantId = null -> should throw unique violation (23505)
        var balance2 = new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 5,
            BlockedQty = 0
        };
        context.StockLocationBalances.Add(balance2);
        Func<Task> action = async () => await context.SaveChangesAsync();
        
        (await action.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be("23505"); // unique_violation
    }
}
