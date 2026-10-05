using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Commands.Adjustments;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
public class Sprint02AdjustmentsTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public Sprint02AdjustmentsTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Adjustment_CreatesCorrectMovementAndBalance()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Arrange
        using (var setupDb = _fixture.CreateContext())
        {
            var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Branch 1" };
            var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "WH 1", Type = "store" };
            var product = new Product { Id = productId, TenantId = tenantId, Name = "Lente", Sku = "SKU1", ProductType = "lens" };
            
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(branch);
            setupDb.Warehouses.Add(warehouse);
            setupDb.Products.Add(product);
            await setupDb.SaveChangesAsync();
        }

        // Act - Positivo
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new CreateStockAdjustmentCommandHandler(service);

            var cmd = new CreateStockAdjustmentCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 10,
                ReasonCode = "inventory_count",
                UserId = userId
            };

            var res = await handler.Handle(cmd, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Assert - Positivo
        using (var db = _fixture.CreateContext())
        {
            var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);
            balance.PhysicalQuantity.Should().Be(10);

            var movement = await db.StockMovements.FirstOrDefaultAsync();
            movement.Should().NotBeNull();
            movement!.MovementType.Should().Be("INVENTORY_ADJUSTMENT_IN");
            movement.PhysicalBefore.Should().Be(0);
            movement.PhysicalDelta.Should().Be(10);
            movement.PhysicalAfter.Should().Be(10);
        }

        // Act - Negativo
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new CreateStockAdjustmentCommandHandler(service);

            var cmd = new CreateStockAdjustmentCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 7,
                ReasonCode = "loss",
                UserId = userId
            };

            var res = await handler.Handle(cmd, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Assert - Negativo
        using (var db = _fixture.CreateContext())
        {
            var balance = await db.StockBalances.SingleAsync(b => b.ProductId == productId);
            balance.PhysicalQuantity.Should().Be(7);

            var movements = await db.StockMovements.Where(m => m.ProductId == productId).OrderByDescending(m => m.CreatedAt).ToListAsync();
            movements.Should().HaveCount(2);

            var lastMovement = movements.First();
            lastMovement.PhysicalBefore.Should().Be(10);
            lastMovement.PhysicalDelta.Should().Be(-3);
            lastMovement.PhysicalAfter.Should().Be(7);
        }
    }

    [Fact]
    public async Task Adjustment_TargetEqualsCurrent_NoMovementCreated()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Branch 1" };
            var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "WH 1", Type = "store" };
            var product = new Product { Id = productId, TenantId = tenantId, Name = "Lente", Sku = "SKU1", ProductType = "lens" };
            
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(branch);
            setupDb.Warehouses.Add(warehouse);
            setupDb.Products.Add(product);
            await setupDb.SaveChangesAsync();
        }

        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new CreateStockAdjustmentCommandHandler(service);

            var cmd = new CreateStockAdjustmentCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                TargetPhysicalQuantity = 0,
                ReasonCode = "inventory_count",
                UserId = userId
            };

            var res = await handler.Handle(cmd, CancellationToken.None);
            res.Success.Should().BeTrue();

            var count = await db.StockMovements.CountAsync(m => m.ProductId == productId);
            count.Should().Be(0); // target = 0, current = 0 -> no delta, no movement
        }
    }

    [Fact]
    public async Task Adjustment_ValidatesReasonAndNotes()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var db = _fixture.CreateContext();
        var service = new StockMovementService(db);
        var handler = new CreateStockAdjustmentCommandHandler(service);

        var cmdNoReason = new CreateStockAdjustmentCommand
        {
            TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
            TargetPhysicalQuantity = 10, ReasonCode = "", UserId = Guid.NewGuid()
        };
        var res1 = await handler.Handle(cmdNoReason, CancellationToken.None);
        res1.Success.Should().BeFalse();
        res1.ErrorCode.Should().Be("REASON_REQUIRED");

        var cmdOtherNoNotes = new CreateStockAdjustmentCommand
        {
            TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
            TargetPhysicalQuantity = 10, ReasonCode = "OTHER", UserId = Guid.NewGuid()
        };
        var res2 = await handler.Handle(cmdOtherNoNotes, CancellationToken.None);
        res2.Success.Should().BeFalse();
        res2.ErrorCode.Should().Be("NOTES_REQUIRED");
    }

    [Fact]
    public async Task Adjustment_Idempotency()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var correlationId = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "B" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "W", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P", Sku = "SKU", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new CreateStockAdjustmentCommandHandler(service);

            var cmd = new CreateStockAdjustmentCommand
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 10, ReasonCode = "inventory_count", UserId = userId, CorrelationId = correlationId
            };

            var res1 = await handler.Handle(cmd, CancellationToken.None);
            res1.Success.Should().BeTrue();

            // Resend with same correlation ID
            var res2 = await handler.Handle(cmd, CancellationToken.None);
            res2.Success.Should().BeTrue();

            // Ensure only one movement was created
            var count = await db.StockMovements.CountAsync(m => m.CorrelationId == correlationId);
            count.Should().Be(1);
        }
    }

    [Fact]
    public async Task Concurrency_AbsoluteAdjustment_And_SaleDeduction_CalculatesCorrectState()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "B" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "W", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P", Sku = "SKU", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        // Set initial stock to 10
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 10, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        // Two parallel operations:
        // Op 1: User A adjusts target = 7
        // Op 2: User B deducts 1 (Sale)
        
        var task1 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            await service.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 7, ReasonCode = "inventory_count", PostingId = Guid.NewGuid().ToString()
            });
        });

        var task2 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            await service.RecordMovementAsync(new StockMovementRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                PhysicalDelta = -1, MovementType = "sale", ReferenceType = "sale", ReferenceId = Guid.NewGuid(),
                PostingId = Guid.NewGuid().ToString()
            });
        });

        await Task.WhenAll(task1, task2);

        // Assert: The mathematical state must be correct depending on who locked first.
        // If Adjustment (target 7) ran first: Physical becomes 7. Then Sale (-1): Physical becomes 6.
        // If Sale (-1) ran first: Physical becomes 9. Then Adjustment (target 7): Physical becomes 7.
        // Both outcomes are consistent with the "Target" logic happening INSIDE the lock!
        using (var verifyDb = _fixture.CreateContext())
        {
            var balance = await verifyDb.StockBalances.SingleAsync(b => b.ProductId == productId);
            balance.PhysicalQuantity.Should().BeOneOf(6m, 7m);

            var movements = await verifyDb.StockMovements.Where(m => m.ProductId == productId).OrderBy(m => m.CreatedAt).ToListAsync();
            movements.Count.Should().Be(3); // 1 initial + 2 concurrent
        }
    }
}
