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

public class PurchaseReceiptReversalTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_reversal_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task ReverseReceiptAsync_Success_EstornosStockAndUpdatesPurchaseOrder()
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
            Status = PurchaseOrderStatus.PartiallyReceived,
            Items = new List<PurchaseOrderItem>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = productId,
                    QuantityOrdered = 10,
                    QuantityReceived = 5,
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
            ReceiptNumber = "REC-2026-000100",
            PurchaseOrderId = po.Id,
            Status = PurchaseReceiptStatus.Posted,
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
                        new()
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            DispositionType = "ACCEPTED",
                            Quantity = 5,
                            WarehouseId = warehouseId
                        }
                    }
                }
            }
        };
        db.PurchaseReceipts.Add(receipt);

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 5,
            BlockedQty = 0
        });

        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQuantity = 5,
            BlockedQuantity = 0
        });

        db.StockMovements.Add(new StockMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalDelta = 5,
            MovementType = "purchase_receipt",
            ReferenceType = $"POST:{receipt.Id}:{receipt.Items.First().Id}:{receipt.Items.First().Dispositions.First().Id}:{warehouseId}"
        });

        await db.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(db);
        var service = new PurchaseReceiptReversalService(db, mockStock);

        // Act
        await service.ReverseReceiptAsync(receipt.Id, userId, "Estorno solicitado pelo gerente financeiro", CancellationToken.None);

        // Assert
        var updatedReceipt = await db.PurchaseReceipts.FindAsync(receipt.Id);
        updatedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Reversed);

        var consolidatedBalance = await db.StockBalances.FirstOrDefaultAsync();
        consolidatedBalance!.PhysicalQuantity.Should().Be(0);

        var updatedPoItem = await db.PurchaseOrderItems.FindAsync(po.Items.First().Id);
        updatedPoItem!.QuantityReceived.Should().Be(0); // Recalculated to 0
    }

    [Fact]
    public async Task ReverseReceiptAsync_Fails_IfStockConsumed()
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
            ReceiptNumber = "REC-2026-000101",
            Status = PurchaseReceiptStatus.Posted,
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
        db.PurchaseReceipts.Add(receipt);

        db.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 2, // Consumed 3 units
            BlockedQty = 0
        });

        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQuantity = 2,
            BlockedQuantity = 0
        });

        await db.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(db);
        var service = new PurchaseReceiptReversalService(db, mockStock);

        // Act
        Func<Task> action = async () => await service.ReverseReceiptAsync(receipt.Id, userId, "Estorno de estoque consumido", CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Estoque insuficiente*");
    }

    [Fact]
    public async Task ReverseReceiptAsync_Fails_IfAlreadyReverted()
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
            ReceiptNumber = "REC-2026-000102",
            Status = PurchaseReceiptStatus.Posted,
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
        db.PurchaseReceipts.Add(receipt);

        db.PurchaseReceiptReversals.Add(new PurchaseReceiptReversal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PurchaseReceiptId = receipt.Id,
            PostingId = Guid.NewGuid(),
            Reason = "Already reversed",
            ExecutedBy = userId,
            ExecutedAt = DateTimeOffset.UtcNow,
            Status = "POSTED"
        });

        await db.SaveChangesAsync();

        var mockStock = new OticaSaas.Application.Services.Inventory.StockMovementService(db);
        var service = new PurchaseReceiptReversalService(db, mockStock);

        // Act
        Func<Task> action = async () => await service.ReverseReceiptAsync(receipt.Id, userId, "Estorno duplicado", CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*já foi revertido*");
    }
}
