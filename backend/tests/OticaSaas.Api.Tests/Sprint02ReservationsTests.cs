using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Commands.Reservations;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
public class Sprint02ReservationsTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public Sprint02ReservationsTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Reservation_Lifecycle_Creates_Releases_Consumes_Correctly()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "B" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "W", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P", Sku = "SKU", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        // 1. Initial Stock: 10
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 10, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid reservationId;

        // 2. Create Reservation (Qty: 3)
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new CreateStockReservationCommandHandler(db, service);

            var cmd = new CreateStockReservationCommand
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                Quantity = 3, ReferenceType = "sale", ReferenceId = Guid.NewGuid(), UserId = userId
            };
            var res = await handler.Handle(cmd, CancellationToken.None);
            res.Success.Should().BeTrue();
            reservationId = db.StockReservations.Single(r => r.ReferenceId == cmd.ReferenceId).Id;
        }

        // Verify balance after creation: Physical=10, Reserved=3, Available=7
        using (var verifyDb = _fixture.CreateContext())
        {
            var b = await verifyDb.StockBalances.SingleAsync(b => b.ProductId == productId);
            b.PhysicalQuantity.Should().Be(10);
            b.ReservedQuantity.Should().Be(3);
            b.AvailableQuantity.Should().Be(7);

            var r = await verifyDb.StockReservations.SingleAsync(r => r.Id == reservationId);
            r.Status.Should().Be("ACTIVE");
            r.Quantity.Should().Be(3);
        }

        // 3. Consume Reservation (Qty: 2) -> partial consumption
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new ConsumeStockReservationCommandHandler(db, service);

            var cmd = new ConsumeStockReservationCommand
            {
                TenantId = tenantId, ReservationId = reservationId, QuantityToConsume = 2, UserId = userId
            };
            var res = await handler.Handle(cmd, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Verify balance after partial consume: Physical=8, Reserved=1, Available=7
        using (var verifyDb = _fixture.CreateContext())
        {
            var b = await verifyDb.StockBalances.SingleAsync(b => b.ProductId == productId);
            b.PhysicalQuantity.Should().Be(8); // Reduced by 2
            b.ReservedQuantity.Should().Be(1); // Reduced by 2
            b.AvailableQuantity.Should().Be(7); // Unchanged

            var r = await verifyDb.StockReservations.SingleAsync(r => r.Id == reservationId);
            r.Status.Should().Be("PARTIALLY_CONSUMED");
            r.ConsumedQuantity.Should().Be(2);
        }

        // 4. Release remaining (Qty: 1)
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new ReleaseStockReservationCommandHandler(db, service);

            var cmd = new ReleaseStockReservationCommand
            {
                TenantId = tenantId, ReservationId = reservationId, UserId = userId, QuantityToRelease = 1m
            };
            var res = await handler.Handle(cmd, CancellationToken.None);
            res.ErrorMessage.Should().BeNull();
            res.Success.Should().BeTrue();
        }

        // Verify balance after release: Physical=8, Reserved=0, Available=8
        using (var verifyDb = _fixture.CreateContext())
        {
            var b = await verifyDb.StockBalances.SingleAsync(b => b.ProductId == productId);
            b.PhysicalQuantity.Should().Be(8);
            b.ReservedQuantity.Should().Be(0);
            b.AvailableQuantity.Should().Be(8);

            var r = await verifyDb.StockReservations.SingleAsync(r => r.Id == reservationId);
            r.Status.Should().Be("RELEASED");
        }
    }

    [Fact]
    public async Task Concurrency_TwoReservationsOnLastUnit_OneSucceedsOneFails()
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

        // Set initial stock to 1
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                TargetPhysicalQuantity = 1, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        // Two parallel reservations for 1 unit
        var t1 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            var handler = new CreateStockReservationCommandHandler(db, service);
            return await handler.Handle(new CreateStockReservationCommand
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                Quantity = 1, ReferenceType = "sale", ReferenceId = Guid.NewGuid(), UserId = Guid.NewGuid()
            }, CancellationToken.None);
        });

        var t2 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            var handler = new CreateStockReservationCommandHandler(db, service);
            return await handler.Handle(new CreateStockReservationCommand
            {
                TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
                Quantity = 1, ReferenceType = "sale", ReferenceId = Guid.NewGuid(), UserId = Guid.NewGuid()
            }, CancellationToken.None);
        });

        var results = await Task.WhenAll(t1, t2);

        // One should succeed, one should fail due to INSUFFICIENT_STOCK
        var successes = results.Count(r => r.Success);
        var failures = results.Count(r => !r.Success);

        successes.Should().Be(1);
        failures.Should().Be(1);
        results.Single(r => !r.Success).ErrorCode.Should().Be("INSUFFICIENT_STOCK");

        // Verify mathematical state: Physical=1, Reserved=1, Available=0
        using (var verifyDb = _fixture.CreateContext())
        {
            var b = await verifyDb.StockBalances.SingleAsync(b => b.ProductId == productId);
            b.PhysicalQuantity.Should().Be(1);
            b.ReservedQuantity.Should().Be(1);
            b.AvailableQuantity.Should().Be(0);
        }
    }
}
