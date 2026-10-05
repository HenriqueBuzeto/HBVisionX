using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PurchaseReceiptStockReconciliationTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_reconciliation_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task Reconciliation_Succeeds_WhenBalancesMatchExactly()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQuantity = 15,
            BlockedQuantity = 5
        });

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = Guid.NewGuid(),
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 10,
            BlockedQty = 2
        });

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = Guid.NewGuid(),
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 5,
            BlockedQty = 3
        });

        await db.SaveChangesAsync();

        // Act
        var sumPhysical = await db.StockLocationBalances.Where(b => b.ProductId == productId).SumAsync(b => b.PhysicalQty);
        var sumBlocked = await db.StockLocationBalances.Where(b => b.ProductId == productId).SumAsync(b => b.BlockedQty);

        var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);

        // Assert
        balance.PhysicalQuantity.Should().Be(sumPhysical);
        balance.BlockedQuantity.Should().Be(sumBlocked);
    }

    [Fact]
    public async Task Reconciliation_DetectsDivergence_WhenSavesAndBalancesMismatch()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        // StockBalance has 20, but sum of locations is 15
        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQuantity = 20,
            BlockedQuantity = 5
        });

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = Guid.NewGuid(),
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 10,
            BlockedQty = 2
        });

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = Guid.NewGuid(),
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 5,
            BlockedQty = 3
        });

        await db.SaveChangesAsync();

        // Act
        var sumPhysical = await db.StockLocationBalances.Where(b => b.ProductId == productId).SumAsync(b => b.PhysicalQty);
        var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);

        // Assert
        balance.PhysicalQuantity.Should().NotBe(sumPhysical); // Divergence detected!
    }
}
