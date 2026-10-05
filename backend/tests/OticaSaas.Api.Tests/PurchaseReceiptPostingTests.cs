using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PurchaseReceiptPostingTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_posting_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task PostReceiptAsync_Success_PostedStatusAndStockMovementUpdates()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000001",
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
                        new()
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            DispositionType = "ACCEPTED",
                            Quantity = 10,
                            WarehouseId = warehouseId
                        }
                    }
                }
            }
        };

        db.PurchaseReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var service = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        var postedReceipt = await db.PurchaseReceipts.FindAsync(receipt.Id);
        postedReceipt.Should().NotBeNull();
        postedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Posted);

        var movements = await db.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().HaveCount(1);
        movements.First().PhysicalDelta.Should().Be(10);
    }

    [Fact]
    public async Task PostReceiptAsync_MixedDispositions_StockBalancesAndPurchaseOrderCorrectlyUpdated()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var standardWarehouseId = Guid.NewGuid();
        var quarantineWarehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Warehouses.Add(new Warehouse { Id = standardWarehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });
        db.Warehouses.Add(new Warehouse { Id = quarantineWarehouseId, TenantId = tenantId, BranchId = branchId, Name = "Quarentena", Type = "QUARANTINE", IsActive = true });

        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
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

        db.PurchaseOrders.Add(po);

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000002",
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

        db.PurchaseReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var service = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        var updatedPoItem = await db.PurchaseOrderItems.FindAsync(po.Items.First().Id);
        updatedPoItem!.QuantityReceived.Should().Be(7); // Only ACCEPTED abates the order

        var movements = await db.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        // 7 accepted + 2 quarantined = 9 movements (Refused at dock does not generate stock movement)
        movements.Should().HaveCount(2);

        var standardMove = movements.Single(m => m.PhysicalDelta == 7);
        standardMove.PhysicalDelta.Should().Be(7);

        var quarantineMove = movements.Single(m => m.PhysicalDelta == 2);
        quarantineMove.PhysicalDelta.Should().Be(2);
    }

    [Fact]
    public async Task PostReceiptAsync_PartialReceipt_SavesPurchaseOrderPartiallyReceivedStatus()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });

        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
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

        db.PurchaseOrders.Add(po);

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000003",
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
                    QuantityInStockUnit = 5,
                    ConversionFactor = 1,
                    ExpectedUnitCost = 100,
                    Dispositions = new List<PurchaseReceiptItemDisposition>
                    {
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = warehouseId }
                    }
                }
            }
        };

        db.PurchaseReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var service = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        var updatedPo = await db.PurchaseOrders.FindAsync(po.Id);
        updatedPo!.Status.Should().Be(PurchaseOrderStatus.PartiallyReceived);
    }

    [Fact]
    public async Task PostReceiptAsync_LastItemException_RollsBackAllTransactionsAndSavesNothing()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000004",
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
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = null } // Invalid for ACCEPTED, will throw exception
                    }
                }
            }
        };

        db.PurchaseReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var service = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        Func<Task> action = async () => await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<Exception>();

        var reloadedReceipt = await db.PurchaseReceipts.FindAsync(receipt.Id);
        reloadedReceipt!.Status.Should().Be(PurchaseReceiptStatus.ReadyToPost); // Should not have changed to Posted
        var movements = await db.StockMovements.Where(m => m.TenantId == tenantId).ToListAsync();
        movements.Should().BeEmpty(); // No movements persisted
    }
}
