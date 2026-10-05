using System;
using System.Threading.Tasks;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public class AccrualDreServiceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public AccrualDreServiceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAccrualStatement_CalculatesAccrualRevenueAndRealCPV_WithTreeHierarchy()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var dreService = new AccrualDreService(context);

        // Product with cost
        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação RayBan Teste DRE",
            Sku = "RB-DRE-01",
            Price = 500m,
            Cost = 200m
        };
        context.Products.Add(product);

        // Completed Sale in Month with canonical cost snapshot
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "V-DRE-001",
            Status = "completed",
            TotalAmount = 1000m,
            SubtotalAmount = 1000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 15, 10, 0, 0, TimeSpan.Zero)
        };
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = product.Id,
            Description = "Armação RayBan",
            Quantity = 2,
            UnitPrice = 500m,
            LineTotal = 1000m,
            UnitCostSnapshot = 200m,
            TotalCostSnapshot = 400m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        });
        context.Sales.Add(sale);

        await context.SaveChangesAsync();

        var filter = new AccrualDreFilter(tenantId, branchId, now.Year, now.Month);
        var dre = await dreService.GetAccrualStatementAsync(filter);

        Assert.NotNull(dre);
        Assert.Equal(1000m, dre.GrossRevenueAmount);
        Assert.Equal(400m, dre.CpvAmount); // 2 unidades x R$ 200.00 custo = R$ 400.00
        Assert.Equal(0m, dre.TreeNodes.Find(n => n.Code == "2")?.Amount); // Impostos fiscais pendentes/sem fallback = 0
        Assert.Equal(1000m, dre.NetRevenueAmount); // 1000 - 0 = 1000
        Assert.Equal(600m, dre.GrossMarginAmount); // 1000 - 400 = 600
    }
}
