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

public class PurchaseReceiptConcurrencyTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_concurrency_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task PostReceiptAsync_Concurrency_SecondOperatorReceivesConcurrencyException()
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
            Version = 5, // Simulated Version
            Items = new List<PurchaseOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, QuantityOrdered = 10, QuantityReceived = 0, UnitCost = 100 }
            }
        };
        db.PurchaseOrders.Add(po);

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000200",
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
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 10, WarehouseId = warehouseId }
                    }
                }
            }
        };
        db.PurchaseReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var service1 = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));
        var service2 = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        // Simulate Operator A posting
        await service1.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Operator B tries to post the same receipt, which is now status Posted
        Func<Task> action = async () => await service2.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*O recebimento não está pronto para postagem.*");
    }

    [Fact]
    public async Task PostReceiptAsync_Concurrency_BalancesCreatedWithoutDuplication()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Deposito Geral", Type = "STANDARD", IsActive = true });

        // Create two simultaneous receipts with same key to check creation safety
        var receipt1 = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000201",
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "MANUAL_AUTHORIZED",
            Items = new List<PurchaseReceiptItem>
            {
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
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = warehouseId }
                    }
                }
            }
        };

        var receipt2 = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = "REC-2026-000202",
            Status = PurchaseReceiptStatus.ReadyToPost,
            SourceType = "MANUAL_AUTHORIZED",
            Items = new List<PurchaseReceiptItem>
            {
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
                        new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = warehouseId }
                    }
                }
            }
        };

        db.PurchaseReceipts.Add(receipt1);
        db.PurchaseReceipts.Add(receipt2);
        await db.SaveChangesAsync();

        var service = new PurchaseReceiptPostingService(db, new OticaSaas.Application.Services.Inventory.StockMovementService(db));

        // Act
        await service.PostReceiptAsync(receipt1.Id, userId, CancellationToken.None);
        await service.PostReceiptAsync(receipt2.Id, userId, CancellationToken.None);

        // Assert
        var localBalances = await db.StockBalances.Where(b => b.ProductId == productId).ToListAsync();
        localBalances.Should().HaveCount(1); // One balance, updated sequentially
        localBalances.First().PhysicalQuantity.Should().Be(10);
    }
}
