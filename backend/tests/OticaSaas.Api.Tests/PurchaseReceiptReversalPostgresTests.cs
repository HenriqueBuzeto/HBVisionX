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
public class PurchaseReceiptReversalPostgresTests
{
    private readonly PostgresTestBase _fixture;

    public PurchaseReceiptReversalPostgresTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ReverseReceiptAsync_Success_EstornosStockAndUpdatesOrder()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, supplierId, productId);

        context.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Armazem Estorno", Type = "STANDARD", IsActive = true });

        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = supplierId,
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
        context.PurchaseOrders.Add(po);

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000555",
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
        context.PurchaseReceipts.Add(receipt);

        context.StockBalances.Add(new StockBalance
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

        context.StockMovements.Add(new StockMovement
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

        await context.SaveChangesAsync();

        var stockMovementService = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
        var service = new PurchaseReceiptReversalService(context, stockMovementService);

        // Act
        await service.ReverseReceiptAsync(receipt.Id, userId, "Estorno integral no Postgres", CancellationToken.None);

        // Assert
        using var checkContext = _fixture.CreateContext();
        var updatedReceipt = await checkContext.PurchaseReceipts.FindAsync(receipt.Id);
        updatedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Reversed);

        var consolidatedBalance = await checkContext.StockBalances.FirstOrDefaultAsync(b => b.TenantId == tenantId);
        consolidatedBalance!.PhysicalQuantity.Should().Be(0);

        var updatedPoItem = await checkContext.PurchaseOrderItems.FindAsync(po.Items.First().Id);
        updatedPoItem!.QuantityReceived.Should().Be(0); // Restored
    }

    [Fact]
    public async Task ReverseReceiptAsync_Fails_IfStockConsumed()
    {
        // Arrange
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        context.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Armazem Estorno Consumido", Type = "STANDARD", IsActive = true });

        var receipt = new PurchaseReceipt
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000444",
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
        context.PurchaseReceipts.Add(receipt);

        context.StockLocationBalances.Add(new StockLocationBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQty = 2, // 3 units were consumed
            BlockedQty = 0
        });

        context.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            ProductVariantId = null,
            PhysicalQuantity = 2,
            BlockedQuantity = 0
        });

        await context.SaveChangesAsync();

        var stockMovementService = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
        var service = new PurchaseReceiptReversalService(context, stockMovementService);

        // Act
        Func<Task> action = async () => await service.ReverseReceiptAsync(receipt.Id, userId, "Estorno de estoque consumido", CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Estoque insuficiente*");
    }
}
