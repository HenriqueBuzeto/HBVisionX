// Rebuild force
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[CollectionDefinition("StockIntegrityPostgresCollection")]
public class StockIntegrityPostgresCollection : ICollectionFixture<PostgresTestBase> { }

[Collection("StockIntegrityPostgresCollection")]
public class StockIntegrityTests
{
    private readonly PostgresTestBase _fixture;

    public StockIntegrityTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task IntegrityChecker_ValidatesMovementsVsBalances_AndDetectsInconsistencies()
    {
        using var db = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        // Must create parent entities for foreign key constraints in Postgres
        var tenant = new Tenant { Id = tenantId, Name = "Test Tenant", CreatedAt = DateTimeOffset.UtcNow };
        var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Test Branch", CreatedAt = DateTimeOffset.UtcNow };
        var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Test Warehouse", CreatedAt = DateTimeOffset.UtcNow };
        var product = new Product { Id = productId, TenantId = tenantId, Name = "Test Product", Sku = "PROD1", CreatedAt = DateTimeOffset.UtcNow };
        
        db.Tenants.Add(tenant);
        db.Branches.Add(branch);
        db.Warehouses.Add(warehouse);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        // 1. BALANCE_MISMATCH
        // Movements say Physical = 15
        db.StockMovements.Add(new StockMovement
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
            MovementType = "IN", PhysicalDelta = 10, CreatedAt = DateTimeOffset.UtcNow
        });
        db.StockMovements.Add(new StockMovement
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
            MovementType = "IN", PhysicalDelta = 5, CreatedAt = DateTimeOffset.UtcNow
        });

        // But the balance says 20! (Inconsistent)
        db.StockBalances.Add(new StockBalance
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, WarehouseId = warehouseId, ProductId = productId,
            PhysicalQuantity = 20
        });

        await db.SaveChangesAsync();

        var checker = new StockIntegrityChecker(db);

        // Act
        var results = await checker.CheckIntegrityAsync(tenantId);

        // Assert
        results.Should().HaveCount(1);
        results.Should().Contain(r => r.IssueType == "BALANCE_MISMATCH" && r.ProductId == productId);
    }
}
