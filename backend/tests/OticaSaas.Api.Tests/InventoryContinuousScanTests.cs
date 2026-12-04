using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Commands.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("Postgres collection")]
[Trait("Category", "InventoryScan")]
public class InventoryContinuousScanTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public InventoryContinuousScanTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    private async Task<(Guid tenantId, Guid branchId, Guid warehouseId, Guid productId, string sku, string barcode, Guid userId)> SetupProductData(string sku, string barcode)
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Tenants.Add(new Tenant { Id = tenantId, Name = "Tenant Scanner Test" });
            setupDb.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Matriz Test" });
            setupDb.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Depósito Principal", Type = "store" });

            var brand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ray-Ban" };
            var model = new ProductModel { Id = Guid.NewGuid(), TenantId = tenantId, BrandId = brand.Id, Name = "Clubmaster", Code = "RB5154" };
            setupDb.ProductBrands.Add(brand);
            setupDb.ProductModels.Add(model);

            var product = new Product
            {
                Id = productId,
                TenantId = tenantId,
                Name = "Armação Ray-Ban Clubmaster",
                Sku = sku,
                BrandId = brand.Id,
                ModelId = model.Id,
                ProductType = "frame"
            };
            setupDb.Products.Add(product);

            setupDb.ProductBarcodes.Add(new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                Barcode = barcode,
                IsPrimary = true,
                Type = "ean"
            });

            await setupDb.SaveChangesAsync();
        }

        return (tenantId, branchId, warehouseId, productId, sku, barcode, userId);
    }

    [Fact]
    public async Task Scan_ValidBarcode_AccumulatesQuantity_AndAudits()
    {
        var (tenantId, branchId, warehouseId, productId, sku, barcode, userId) = await SetupProductData("SKU-RAY-01", "7891000200300");

        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            var createHandler = new CreateInventoryCommandHandler(db);
            inventoryId = await createHandler.Handle(new CreateInventoryCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ScopeType = "CATEGORY",
                UserId = userId
            }, CancellationToken.None);

            var startHandler = new StartInventoryCommandHandler(db);
            await startHandler.Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        // Scan 1: 1 unit
        using (var db = _fixture.CreateContext())
        {
            var scanHandler = new ScanInventoryBarcodeCommandHandler(db);
            var res1 = await scanHandler.Handle(new ScanInventoryBarcodeCommand
            {
                InventoryId = inventoryId,
                TenantId = tenantId,
                UserId = userId,
                Barcode = barcode,
                Quantity = 1,
                OperationId = "BIP-001"
            }, CancellationToken.None);

            res1.Success.Should().BeTrue();
            res1.TotalItemCountedQuantity.Should().Be(1);
            res1.AttemptNumber.Should().Be(1);
            res1.BrandName.Should().Be("Ray-Ban");
            res1.ModelName.Should().Be("Clubmaster");
        }

        // Scan 2: same barcode (legitimate repetition of frame in physical store) -> total = 2
        using (var db = _fixture.CreateContext())
        {
            var scanHandler = new ScanInventoryBarcodeCommandHandler(db);
            var res2 = await scanHandler.Handle(new ScanInventoryBarcodeCommand
            {
                InventoryId = inventoryId,
                TenantId = tenantId,
                UserId = userId,
                Barcode = barcode,
                Quantity = 1,
                OperationId = "BIP-002"
            }, CancellationToken.None);

            res2.Success.Should().BeTrue();
            res2.TotalItemCountedQuantity.Should().Be(2);
            res2.AttemptNumber.Should().Be(2);
        }

        // Verify PostgreSQL persistence & audit
        using (var db = _fixture.CreateContext())
        {
            var item = await db.StockInventoryItems
                .Include(i => i.Counts)
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId && i.ProductId == productId);

            item.Should().NotBeNull();
            item!.FinalCountedQuantity.Should().Be(2);
            item.Counts.Should().HaveCount(2);

            var auditEvents = await db.AuditEvents
                .Where(a => a.TenantId == tenantId && a.Action == "INVENTORY_SCAN_COUNT")
                .ToListAsync();

            auditEvents.Should().HaveCount(2);
        }
    }

    [Fact]
    public async Task Scan_UnknownBarcode_ThrowsKeyNotFoundException()
    {
        var (tenantId, branchId, warehouseId, _, _, _, userId) = await SetupProductData("SKU-INV-02", "7891111111111");

        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            var createHandler = new CreateInventoryCommandHandler(db);
            inventoryId = await createHandler.Handle(new CreateInventoryCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ScopeType = "CATEGORY",
                UserId = userId
            }, CancellationToken.None);

            var startHandler = new StartInventoryCommandHandler(db);
            await startHandler.Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);
        }

        using (var db = _fixture.CreateContext())
        {
            var scanHandler = new ScanInventoryBarcodeCommandHandler(db);
            var act = async () => await scanHandler.Handle(new ScanInventoryBarcodeCommand
            {
                InventoryId = inventoryId,
                TenantId = tenantId,
                UserId = userId,
                Barcode = "9999999999999", // non existent
                Quantity = 1
            }, CancellationToken.None);

            await act.Should().ThrowAsync<KeyNotFoundException>();
        }
    }

    [Fact]
    public async Task CorrectCount_ModifiesFinalCount_AndAuditsCorrectly()
    {
        var (tenantId, branchId, warehouseId, productId, sku, barcode, userId) = await SetupProductData("SKU-CORRECT-01", "7892222222222");

        Guid inventoryId;
        using (var db = _fixture.CreateContext())
        {
            var createHandler = new CreateInventoryCommandHandler(db);
            inventoryId = await createHandler.Handle(new CreateInventoryCommand
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ScopeType = "CATEGORY",
                UserId = userId
            }, CancellationToken.None);

            var startHandler = new StartInventoryCommandHandler(db);
            await startHandler.Handle(new StartInventoryCommand { InventoryId = inventoryId, TenantId = tenantId, UserId = userId }, CancellationToken.None);

            // Initial scan: count = 5
            var scanHandler = new ScanInventoryBarcodeCommandHandler(db);
            await scanHandler.Handle(new ScanInventoryBarcodeCommand
            {
                InventoryId = inventoryId,
                TenantId = tenantId,
                UserId = userId,
                Barcode = barcode,
                Quantity = 5
            }, CancellationToken.None);
        }

        // Operator made mistake, corrects count to 3
        using (var db = _fixture.CreateContext())
        {
            var correctHandler = new CorrectInventoryCountCommandHandler(db);
            var result = await correctHandler.Handle(new CorrectInventoryCountCommand
            {
                InventoryId = inventoryId,
                TenantId = tenantId,
                UserId = userId,
                Barcode = barcode,
                TargetQuantity = 3,
                Reason = "Reconferência física manual"
            }, CancellationToken.None);

            result.Success.Should().BeTrue();
            result.TotalItemCountedQuantity.Should().Be(3);
        }

        // Check DB
        using (var db = _fixture.CreateContext())
        {
            var item = await db.StockInventoryItems
                .Include(i => i.Counts)
                .FirstOrDefaultAsync(i => i.InventoryId == inventoryId && i.ProductId == productId);

            item!.FinalCountedQuantity.Should().Be(3);
            item.Counts.Should().HaveCount(2); // 1 scan + 1 correction

            var correctionAudit = await db.AuditEvents
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Action == "INVENTORY_COUNT_CORRECTION");

            correctionAudit.Should().NotBeNull();
            correctionAudit!.Before.Should().Contain("5");
            correctionAudit.After.Should().Contain("3");
        }
    }

    [Fact]
    public async Task CrossTenant_Scan_IsBlocked_WithKeyNotFound()
    {
        var (tenantA, branchA, warehouseA, _, _, barcodeA, userA) = await SetupProductData("SKU-TENANT-A", "7893333333333");
        var tenantB = Guid.NewGuid();

        Guid inventoryIdA;
        using (var db = _fixture.CreateContext())
        {
            var createHandler = new CreateInventoryCommandHandler(db);
            inventoryIdA = await createHandler.Handle(new CreateInventoryCommand
            {
                TenantId = tenantA,
                BranchId = branchA,
                WarehouseId = warehouseA,
                ScopeType = "CATEGORY",
                UserId = userA
            }, CancellationToken.None);

            var startHandler = new StartInventoryCommandHandler(db);
            await startHandler.Handle(new StartInventoryCommand { InventoryId = inventoryIdA, TenantId = tenantA, UserId = userA }, CancellationToken.None);
        }

        // Tenant B attempts to scan product using inventory of Tenant A
        using (var db = _fixture.CreateContext())
        {
            var scanHandler = new ScanInventoryBarcodeCommandHandler(db);
            var act = async () => await scanHandler.Handle(new ScanInventoryBarcodeCommand
            {
                InventoryId = inventoryIdA,
                TenantId = tenantB, // Wrong Tenant!
                UserId = Guid.NewGuid(),
                Barcode = barcodeA,
                Quantity = 1
            }, CancellationToken.None);

            await act.Should().ThrowAsync<KeyNotFoundException>();
        }
    }
}
