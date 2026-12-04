using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Commands.Transfers;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Constants;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
public class Sprint02TransfersTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public Sprint02TransfersTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Transfer_Lifecycle_CriticalScenario()
    {
        var tenantId = Guid.NewGuid();
        var originBranchId = Guid.NewGuid();
        var destBranchId = Guid.NewGuid();
        var originWhId = Guid.NewGuid();
        var destWhId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(new Branch { Id = originBranchId, TenantId = tenantId, Name = "B1", Cnpj = "11222333000181" });
            setupDb.Branches.Add(new Branch { Id = destBranchId, TenantId = tenantId, Name = "B2", Cnpj = "11222333000262" });
            setupDb.Warehouses.Add(new Warehouse { Id = originWhId, TenantId = tenantId, BranchId = originBranchId, Name = "W1", Type = "store" });
            setupDb.Warehouses.Add(new Warehouse { Id = destWhId, TenantId = tenantId, BranchId = destBranchId, Name = "W2", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P", Sku = "SKU", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        // Origem: Physical = 5, Available = 5
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = originBranchId, WarehouseId = originWhId, ProductId = productId,
                TargetPhysicalQuantity = 5, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        Guid transferId;

        // 1. Request Transfer: 3 units
        using (var db = _fixture.CreateContext())
        {
            var handler = new RequestStockTransferCommandHandler(db);
            var cmd = new RequestStockTransferCommand
            {
                TenantId = tenantId, OriginBranchId = originBranchId, DestinationBranchId = destBranchId,
                OriginWarehouseId = originWhId, DestinationWarehouseId = destWhId, UserId = userId,
                Items = new List<TransferItemDto> { new TransferItemDto { ProductId = productId, RequestedQuantity = 3 } }
            };
            transferId = await handler.Handle(cmd, CancellationToken.None);
            transferId.Should().NotBeEmpty();
        }

        // 2. Dispatch Transfer
        using (var db = _fixture.CreateContext())
        {
            var service = new StockMovementService(db);
            var handler = new DispatchStockTransferCommandHandler(db, service);
            var res = await handler.Handle(new DispatchStockTransferCommand
            {
                TenantId = tenantId, TransferId = transferId, UserId = userId
            }, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Verify After DISPATCH:
        // Origem Physical = 2
        // Destino Physical = 0
        // Em trânsito = 3
        using (var verifyDb = _fixture.CreateContext())
        {
            var t = await verifyDb.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            t.Status.Should().Be("DISPATCHED");
            var item = t.Items.First();
            (item.DispatchedQuantity - item.ReceivedQuantity).Should().Be(3);

            var originBal = await verifyDb.StockBalances.SingleAsync(b => b.WarehouseId == originWhId);
            originBal.PhysicalQuantity.Should().Be(2);

            var destBal = await verifyDb.StockBalances.SingleOrDefaultAsync(b => b.WarehouseId == destWhId);
            (destBal?.PhysicalQuantity ?? 0).Should().Be(0);
        }

        // 3. Receive Partial: 2 units
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            var itemId = t.Items.First().Id;
            var service = new StockMovementService(db);
            var handler = new ReceiveStockTransferCommandHandler(db, service);
            var res = await handler.Handle(new ReceiveStockTransferCommand
            {
                TenantId = tenantId, TransferId = transferId, UserId = userId,
                Items = new List<ReceiveTransferItemDto> { new ReceiveTransferItemDto { TransferItemId = itemId, ReceivedQuantity = 2 } }
            }, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Verify After PARTIAL RECEIVE:
        // Origem Physical = 2
        // Destino Physical = 2
        // Em trânsito = 1
        // Status = PARTIALLY_RECEIVED
        using (var verifyDb = _fixture.CreateContext())
        {
            var t = await verifyDb.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            t.Status.Should().Be("PARTIALLY_RECEIVED");
            var item = t.Items.First();
            (item.DispatchedQuantity - item.ReceivedQuantity).Should().Be(1);

            var originBal = await verifyDb.StockBalances.SingleAsync(b => b.WarehouseId == originWhId);
            originBal.PhysicalQuantity.Should().Be(2);

            var destBal = await verifyDb.StockBalances.SingleAsync(b => b.WarehouseId == destWhId);
            destBal.PhysicalQuantity.Should().Be(2);
        }

        // 4. Second Receive: 1 unit
        using (var db = _fixture.CreateContext())
        {
            var t = await db.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            var itemId = t.Items.First().Id;
            var service = new StockMovementService(db);
            var handler = new ReceiveStockTransferCommandHandler(db, service);
            var res = await handler.Handle(new ReceiveStockTransferCommand
            {
                TenantId = tenantId, TransferId = transferId, UserId = userId,
                Items = new List<ReceiveTransferItemDto> { new ReceiveTransferItemDto { TransferItemId = itemId, ReceivedQuantity = 1 } }
            }, CancellationToken.None);
            res.Success.Should().BeTrue();
        }

        // Verify After SECOND RECEIVE:
        // Destino Physical = 3
        // Em trânsito = 0
        // Status = RECEIVED
        using (var verifyDb = _fixture.CreateContext())
        {
            var t = await verifyDb.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transferId);
            t.Status.Should().BeOneOf(StockTransferConstants.StatusCompleted, "RECEIVED");
            var item = t.Items.First();
            (item.DispatchedQuantity - item.ReceivedQuantity).Should().Be(0);
            item.ReceivedQuantity.Should().Be(3);

            var destBal = await verifyDb.StockBalances.SingleAsync(b => b.WarehouseId == destWhId);
            destBal.PhysicalQuantity.Should().Be(3);
        }
    }

    [Fact]
    public async Task Concurrency_TwoTransfersOnLastUnit_OneSucceedsOneFails()
    {
        var tenantId = Guid.NewGuid();
        var originBranchId = Guid.NewGuid();
        var destBranchId = Guid.NewGuid();
        var originWhId = Guid.NewGuid();
        var destWhId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "T" });
            setupDb.Branches.Add(new Branch { Id = originBranchId, TenantId = tenantId, Name = "B1", Cnpj = "11222333000181" });
            setupDb.Branches.Add(new Branch { Id = destBranchId, TenantId = tenantId, Name = "B2", Cnpj = "11222333000262" });
            setupDb.Warehouses.Add(new Warehouse { Id = originWhId, TenantId = tenantId, BranchId = originBranchId, Name = "W1", Type = "store" });
            setupDb.Warehouses.Add(new Warehouse { Id = destWhId, TenantId = tenantId, BranchId = destBranchId, Name = "W2", Type = "store" });
            setupDb.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P", Sku = "SKU", ProductType = "lens" });
            await setupDb.SaveChangesAsync();
        }

        // Set initial stock to 1
        using (var dbInit = _fixture.CreateContext())
        {
            var s = new StockMovementService(dbInit);
            await s.AdjustPhysicalQuantityAsync(new StockAdjustmentRequestDto
            {
                TenantId = tenantId, BranchId = originBranchId, WarehouseId = originWhId, ProductId = productId,
                TargetPhysicalQuantity = 1, ReasonCode = "initial", PostingId = Guid.NewGuid().ToString()
            });
        }

        // Pre-create 2 transfers
        Guid transfer1Id, transfer2Id;
        using (var db = _fixture.CreateContext())
        {
            var handler = new RequestStockTransferCommandHandler(db);
            transfer1Id = await handler.Handle(new RequestStockTransferCommand { TenantId = tenantId, OriginBranchId = originBranchId, DestinationBranchId = destBranchId, OriginWarehouseId = originWhId, DestinationWarehouseId = destWhId, UserId = userId, Items = new List<TransferItemDto> { new TransferItemDto { ProductId = productId, RequestedQuantity = 1 } } }, CancellationToken.None);
            transfer2Id = await handler.Handle(new RequestStockTransferCommand { TenantId = tenantId, OriginBranchId = originBranchId, DestinationBranchId = destBranchId, OriginWarehouseId = originWhId, DestinationWarehouseId = destWhId, UserId = userId, Items = new List<TransferItemDto> { new TransferItemDto { ProductId = productId, RequestedQuantity = 1 } } }, CancellationToken.None);
        }

        // Dispatch concurrently
        var t1 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            var handler = new DispatchStockTransferCommandHandler(db, service);
            return await handler.Handle(new DispatchStockTransferCommand { TenantId = tenantId, TransferId = transfer1Id, UserId = userId }, CancellationToken.None);
        });

        var t2 = Task.Run(async () =>
        {
            using var db = _fixture.CreateContext();
            var service = new StockMovementService(db);
            var handler = new DispatchStockTransferCommandHandler(db, service);
            return await handler.Handle(new DispatchStockTransferCommand { TenantId = tenantId, TransferId = transfer2Id, UserId = userId }, CancellationToken.None);
        });

        var results = await Task.WhenAll(t1, t2);

        var successes = results.Count(r => r.Success);
        var failures = results.Count(r => !r.Success);

        successes.Should().Be(1);
        failures.Should().Be(1);
        results.Single(r => !r.Success).ErrorCode.Should().Be("INSUFFICIENT_STOCK");

        // Verify state: Physical=0, InTransit=1
        using (var verifyDb = _fixture.CreateContext())
        {
            var originBal = await verifyDb.StockBalances.SingleAsync(b => b.WarehouseId == originWhId);
            originBal.PhysicalQuantity.Should().Be(0);

            var t1Obj = await verifyDb.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transfer1Id);
            var t2Obj = await verifyDb.StockTransfers.Include(x => x.Items).SingleAsync(x => x.Id == transfer2Id);

            int transitSum = t1Obj.Items.Sum(x => (int)(x.DispatchedQuantity - x.ReceivedQuantity)) + t2Obj.Items.Sum(x => (int)(x.DispatchedQuantity - x.ReceivedQuantity));
            transitSum.Should().Be(1); // Only one transfer dispatched successfully
        }
    }
}
