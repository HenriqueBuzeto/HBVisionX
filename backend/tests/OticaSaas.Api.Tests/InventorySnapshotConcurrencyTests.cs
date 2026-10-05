using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Commands.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
[Trait("Category", "InventoryConcurrency")]
public class InventorySnapshotConcurrencyTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public InventorySnapshotConcurrencyTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private async Task<(Guid tenantId, Guid branchId, Guid warehouseId, Guid productId, Guid userId)> SetupBaseData()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant T" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Branch" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "WH", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "Lente", Sku = "SKU1", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 10, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        return (tenantId, branchId, warehouseId, productId, userId);
    }

    [Fact]
    public async Task Inventory_BaseTest_NoMovements_NoAdjustments()
    {
        var (tenantId, branchId, warehouseId, productId, userId) = await SetupBaseData();

        // 1. Create Inventory
        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            var handler = new CreateInventoryCommandHandler(db);
            inventoryId = await handler.Handle(new CreateInventoryCommand
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId,
                ScopeType = "CATEGORY", UserId = userId
            }, CancellationToken.None);
        }

        // 2. Start (Snapshot)
        using (var db = _fixture.CreateContext())
        {
            var handler = new StartInventoryCommandHandler(db);
            await handler.Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // 3. Count
        using (var db = _fixture.CreateContext())
        {
            var handler = new SubmitInventoryCountCommandHandler(db);
            await handler.Handle(new SubmitInventoryCountCommand { InventoryId = inventoryId, TenantId = tenantId, ProductId = productId, CountedQuantity = 10, UserId = userId }, CancellationToken.None);
        }

        // 4. Review & Approve
        using (var db = _fixture.CreateContext())
        {
            var inv = await db.StockInventories.FirstAsync(x => x.Id == inventoryId);
            inv.Status = "REVIEW"; // Simulate administrative transition to Review
            await db.SaveChangesAsync();

            var handler = new ApproveInventoryCommandHandler(db);
            await handler.Handle(new ApproveInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // 5. Post
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new PostInventoryCommandHandler(db, service);
            await handler.Handle(new PostInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // 6. Assert
        using (var db = _fixture.CreateContext())
        {
            var item = await db.StockInventoryItems.FirstAsync(x => x.InventoryId == inventoryId && x.ProductId == productId);
            item.SnapshotQuantity.Should().Be(10);
            item.ExpectedAtFinalCount.Should().Be(10);
            item.DifferenceQuantity.Should().Be(0);

            var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);
            balance.PhysicalQuantity.Should().Be(10);

            // No adjustments generated
            var count = await db.StockMovements.CountAsync(m => m.ReferenceId == inventoryId);
            count.Should().Be(0);
        }
    }

    [Fact]
    public async Task Inventory_SaleBeforeCount_ExpectedIsLower_NoDifference()
    {
        var (tenantId, branchId, warehouseId, productId, userId) = await SetupBaseData();

        Guid inventoryId;

        // 1. Create & Start (Snapshot = 10)
        using (var db = _fixture.CreateContext())
        {
            inventoryId = await new CreateInventoryCommandHandler(db).Handle(new CreateInventoryCommand { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ScopeType = "CATEGORY", UserId = userId }, CancellationToken.None);
            await new StartInventoryCommandHandler(db).Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // 2. Sale before count (-2)
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            await service.RecordMovementAsync(new StockMovementRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                PhysicalDelta = -2, MovementType = "SALE", ReferenceType = "SALE", ReferenceId = Guid.NewGuid(), PostingId = Guid.NewGuid().ToString()
            });
        }

        // 3. Count (8)
        using (var db = _fixture.CreateContext())
        {
            await new SubmitInventoryCountCommandHandler(db).Handle(new SubmitInventoryCountCommand { InventoryId = inventoryId, TenantId = tenantId, ProductId = productId, CountedQuantity = 8, UserId = userId }, CancellationToken.None);
        }

        // 4. Review & Approve
        using (var db = _fixture.CreateContext())
        {
            var inv = await db.StockInventories.FirstAsync(x => x.Id == inventoryId);
            inv.Status = "REVIEW";
            await db.SaveChangesAsync();
            await new ApproveInventoryCommandHandler(db).Handle(new ApproveInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // 5. Assert Expected=8, Difference=0
        using (var db = _fixture.CreateContext())
        {
            var item = await db.StockInventoryItems.FirstAsync(x => x.InventoryId == inventoryId && x.ProductId == productId);
            item.SnapshotQuantity.Should().Be(10);
            item.ExpectedAtFinalCount.Should().Be(8);
            item.DifferenceQuantity.Should().Be(0);
        }
    }

    [Fact]
    public async Task Inventory_SaleAfterCount_ExpectedNotAffected_FinalBalanceCorrect()
    {
        var (tenantId, branchId, warehouseId, productId, userId) = await SetupBaseData();

        Guid inventoryId;

        using (var db = _fixture.CreateContext())
        {
            inventoryId = await new CreateInventoryCommandHandler(db).Handle(new CreateInventoryCommand { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ScopeType = "CATEGORY", UserId = userId }, CancellationToken.None);
            await new StartInventoryCommandHandler(db).Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            await service.RecordMovementAsync(new StockMovementRequestDto { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId, PhysicalDelta = -2, MovementType = "SALE", ReferenceType = "SALE", ReferenceId = Guid.NewGuid(), PostingId = Guid.NewGuid().ToString() });
        }

        // Count = 7 (so expected is 8, difference -1)
        using (var db = _fixture.CreateContext())
        {
            await new SubmitInventoryCountCommandHandler(db).Handle(new SubmitInventoryCountCommand { InventoryId = inventoryId, TenantId = tenantId, ProductId = productId, CountedQuantity = 7, UserId = userId }, CancellationToken.None);
        }

        // Sale AFTER count
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            await service.RecordMovementAsync(new StockMovementRequestDto { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId, PhysicalDelta = -1, MovementType = "SALE", ReferenceType = "SALE", ReferenceId = Guid.NewGuid(), PostingId = Guid.NewGuid().ToString() });
        }

        using (var db = _fixture.CreateContext())
        {
            var inv = await db.StockInventories.FirstAsync(x => x.Id == inventoryId);
            inv.Status = "REVIEW";
            await db.SaveChangesAsync();
            await new ApproveInventoryCommandHandler(db).Handle(new ApproveInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
            
            var service = new StockMovementService(db);
            await new PostInventoryCommandHandler(db, service).Handle(new PostInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // Assertions
        using (var db = _fixture.CreateContext())
        {
            var item = await db.StockInventoryItems.FirstAsync(x => x.InventoryId == inventoryId && x.ProductId == productId);
            item.ExpectedAtFinalCount.Should().Be(8);
            item.FinalCountedQuantity.Should().Be(7);
            item.DifferenceQuantity.Should().Be(-1);

            // Initial: 10
            // Sale Before: -2 (Balance 8)
            // Sale After: -1 (Balance 7)
            // Post Diff: -1
            // Final Balance: 6
            var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);
            balance.PhysicalQuantity.Should().Be(6);
        }
    }

    [Fact]
    public async Task Inventory_NotCounted_Vs_CountedZero_HaveDifferentStates()
    {
        var (tenantId, branchId, warehouseId, productId, userId) = await SetupBaseData();

        var productId2 = Guid.NewGuid();
        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Products.Add(new Product { Id = productId2, TenantId = tenantId, Name = "Armação", Sku = "SKU2", ProductType = "frame" });
            await setupDb.SaveChangesAsync();
            
            var s = new StockMovementService(setupDb);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId2,
                TargetPhysicalQuantity = 5, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            inventoryId = await new CreateInventoryCommandHandler(db).Handle(new CreateInventoryCommand { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ScopeType = "CATEGORY", UserId = userId }, CancellationToken.None);
            await new StartInventoryCommandHandler(db).Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // Count productId (CountedQuantity = 0)
        // DO NOT count productId2 (Not Counted)
        using (var db = _fixture.CreateContext())
        {
            await new SubmitInventoryCountCommandHandler(db).Handle(new SubmitInventoryCountCommand { InventoryId = inventoryId, TenantId = tenantId, ProductId = productId, CountedQuantity = 0, UserId = userId }, CancellationToken.None);
        }

        using (var db = _fixture.CreateContext())
        {
            var item1 = await db.StockInventoryItems.FirstAsync(x => x.InventoryId == inventoryId && x.ProductId == productId);
            var item2 = await db.StockInventoryItems.FirstAsync(x => x.InventoryId == inventoryId && x.ProductId == productId2);

            item1.FinalCountedQuantity.Should().Be(0); // Counted zero
            item2.FinalCountedQuantity.Should().BeNull(); // Not counted

            // Attempt to approve should fail due to uncounted item
            var inv = await db.StockInventories.FirstAsync(x => x.Id == inventoryId);
            inv.Status = "REVIEW";
            await db.SaveChangesAsync();
            
            var handler = new ApproveInventoryCommandHandler(db);
            Func<Task> act = async () => await handler.Handle(new ApproveInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
            
            await act.Should().ThrowAsync<Exception>().WithMessage("Cannot approve inventory with uncounted items.");
        }
    }

    [Fact]
    public async Task Inventory_PostIsIdempotent()
    {
        var (tenantId, branchId, warehouseId, productId, userId) = await SetupBaseData();

        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            inventoryId = await new CreateInventoryCommandHandler(db).Handle(new CreateInventoryCommand { TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ScopeType = "CATEGORY", UserId = userId }, CancellationToken.None);
            await new StartInventoryCommandHandler(db).Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
            await new SubmitInventoryCountCommandHandler(db).Handle(new SubmitInventoryCountCommand { InventoryId = inventoryId, TenantId = tenantId, ProductId = productId, CountedQuantity = 7, UserId = userId }, CancellationToken.None);
            
            var inv = await db.StockInventories.FirstAsync(x => x.Id == inventoryId);
            inv.Status = "REVIEW";
            await db.SaveChangesAsync();
            await new ApproveInventoryCommandHandler(db).Handle(new ApproveInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // POST twice
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new PostInventoryCommandHandler(db, service);
            await handler.Handle(new PostInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new PostInventoryCommandHandler(db, service);
            Func<Task> act = async () => await handler.Handle(new PostInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
            
            await act.Should().ThrowAsync<Exception>().WithMessage("*Expected APPROVED*");
            
            // Adjustments created
            var count = await db.StockMovements.CountAsync(m => m.ReferenceId == inventoryId);
            count.Should().Be(1); // Only 1 adjustment (difference = -3), not duplicated!
        }
    }
}
