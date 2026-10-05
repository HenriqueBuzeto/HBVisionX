using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReceiptPostingPostgresTests
{
    private readonly PostgresTestBase _fixture;

    public PurchaseReceiptPostingPostgresTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task PostReceiptAsync_Success_UpdatesPostgresCorrectly()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        context.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Armazem Central Postgres",
            Type = "STANDARD",
            IsActive = true
        });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000999",
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "MANUAL_AUTHORIZED",
            Items = new List<PurchaseReceiptItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityInStockUnit = 10,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 150,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 10, WarehouseId = warehouseId }
                    }
                }
            }
        };

        context.PurchaseReceipts.Add(receipt);
        await context.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
        var service = new PurchaseReceiptPostingService(context, mockStock);

        // Act
        await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        using var checkContext = _fixture.CreateContext();
        var postedReceipt = await checkContext.PurchaseReceipts.FindAsync(receipt.Id);
        postedReceipt.Should().NotBeNull();
        postedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Posted);

        var movements = await checkContext.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().HaveCount(1);
        movements.First().PhysicalDelta.Should().Be(10);
    }

    [Fact]
    public async Task PostReceiptAsync_MixedDispositions_UpdatesBalancesAndOrderCorrectly()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var standardWarehouseId = Guid.NewGuid();
        var quarantineWarehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, supplierId, productId);

        context.Warehouses.Add(new Warehouse { Id = standardWarehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });
        context.Warehouses.Add(new Warehouse { Id = quarantineWarehouseId, TenantId = tenantId, BranchId = branchId, Name = "Quarentena", Type = "QUARANTINE", IsActive = true });

        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = supplierId,
            Status = PurchaseOrderStatus.Approved,
            Items = new List<PurchaseOrderItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityOrdered = 10,
                    QuantityReceived = 0,
                    UnitCost = 100
                }
            }
        };
        context.PurchaseOrders.Add(po);

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000888",
            PurchaseOrderId = po.Id,
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "ORDER",
            Items = new List<PurchaseReceiptItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    PurchaseOrderItemId = po.Items.First().Id,
                    QuantityInStockUnit = 10,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 100,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 7, WarehouseId = standardWarehouseId },
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "QUARANTINED", Quantity = 2, WarehouseId = quarantineWarehouseId },
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "REFUSED_AT_DOCK", Quantity = 1, WarehouseId = null }
                    }
                }
            }
        };

        context.PurchaseReceipts.Add(receipt);
        await context.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
        var service = new PurchaseReceiptPostingService(context, mockStock);

        // Act
        await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        using var checkContext = _fixture.CreateContext();
        var updatedPoItem = await checkContext.PurchaseOrderItems.FindAsync(po.Items.First().Id);
        updatedPoItem!.QuantityReceived.Should().Be(7); // Only ACCEPTED abates order

        var movements = await checkContext.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().HaveCount(2); // Accepted and Quarantined only (Refused at dock is 0)

        var standardMove = movements.Single(m => m.PhysicalDelta == 7);
        standardMove.PhysicalDelta.Should().Be(7);

        var quarantineMove = movements.Single(m => m.PhysicalDelta == 2);
        quarantineMove.PhysicalDelta.Should().Be(2);
    }

    [Fact]
    public async Task PostReceiptAsync_LastItemException_RollsBackAllTransactionsAndSavesNothing()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        context.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Armazem Rollback",
            Type = "STANDARD",
            IsActive = true
        });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000777",
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "MANUAL_AUTHORIZED",
            Items = new List<PurchaseReceiptItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityInStockUnit = 10,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 100,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 10, WarehouseId = warehouseId }
                    }
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityInStockUnit = 5,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 100,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = null } // Invalid: will throw exception
                    }
                }
            }
        };

        context.PurchaseReceipts.Add(receipt);
        await context.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
        var service = new PurchaseReceiptPostingService(context, mockStock);

        // Act
        Func<Task> action = async () => await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<Exception>();

        // Query again using a fresh context and connection
        using var checkContext = _fixture.CreateContext();
        var reloadedReceipt = await checkContext.PurchaseReceipts.FindAsync(receipt.Id);
        reloadedReceipt!.Status.Should().Be(PurchaseReceiptStatus.ReadyToPost); // Remained ReadyToPost

        var movements = await checkContext.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().BeEmpty(); // Complete rollback!
    }
}
