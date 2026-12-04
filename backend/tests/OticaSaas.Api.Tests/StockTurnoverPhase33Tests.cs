using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Features.Stock.Queries.Turnover;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class StockTurnoverPhase33Tests
{
    private AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"OticaSaas_Turnover_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task Turnover_CalculatesCogsAndAverageValuedStock_Accurately()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Ótica Central Matriz",
            Cnpj = "12.345.678/0001-90"
        };
        db.Branches.Add(branch);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação Titanium Classic",
            Sku = "TIT-001",
            Cost = 100m,
            Price = 300m,
            StockControl = true,
            Status = "active"
        };
        db.Products.Add(product);

        // Saldo atual de 10 unidades com custo médio de 100
        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            PhysicalQuantity = 10m,
            ReservedQuantity = 0m,
            AverageCost = 100m
        };
        db.StockBalances.Add(balance);

        // Venda de 5 unidades com UnitCostSnapshot = 100m nos últimos 15 dias
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow.AddDays(-15),
            TotalAmount = 1500m
        };
        db.Sales.Add(sale);

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            BranchId = branch.Id,
            ProductId = product.Id,
            Quantity = 5m,
            UnitPrice = 300m,
            LineTotal = 1500m,
            UnitCostSnapshot = 100m,
            TotalCostSnapshot = 500m,
            Sale = sale
        };
        db.SaleItems.Add(saleItem);

        await db.SaveChangesAsync();

        var handler = new GetTurnoverItemsQueryHandler(db);
        var query = new GetTurnoverItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            PeriodDays = 30,
            CanViewCosts = true
        };

        // Act
        var result = await handler.Handle(query, default);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Equal(5m, item.QuantitySold);
        Assert.Equal(500m, item.TotalCogs); // CMV = 5 * 100
        Assert.Equal(1000m, item.CurrentStockValue); // 10 * 100
        Assert.NotNull(item.TurnoverRatio);
        Assert.True(item.TurnoverRatio > 0);
        Assert.Equal(TurnoverConstants.ClassA, item.AbcClass);
        Assert.NotNull(item.CoverageDays);
    }

    [Fact]
    public async Task Turnover_HandlesZeroSalesAndNoDemand_ExplicitlyWithoutFictitiousNumbers()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Filial Shopping",
            Cnpj = "12.345.678/0002-71"
        };
        db.Branches.Add(branch);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação Sem Venda",
            Sku = "SEM-001",
            Cost = 50m,
            Price = 150m,
            StockControl = true,
            Status = "active"
        };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            PhysicalQuantity = 8m,
            AverageCost = 50m
        };
        db.StockBalances.Add(balance);
        await db.SaveChangesAsync();

        var handler = new GetTurnoverItemsQueryHandler(db);
        var query = new GetTurnoverItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            PeriodDays = 30,
            CanViewCosts = true
        };

        // Act
        var result = await handler.Handle(query, default);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Equal(0m, item.QuantitySold);
        Assert.Equal(TurnoverConstants.ClassNoSales, item.AbcClass);
        Assert.Equal(TurnoverConstants.CoverageNoDemand, item.CoverageStatus);
        Assert.Null(item.CoverageDays); // Sem consumo no período: null, não número arbitrário
    }

    [Fact]
    public async Task Turnover_ProtectsCostData_WhenUserLacksCostPermission()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Filial Centro",
            Cnpj = "12.345.678/0003-52"
        };
        db.Branches.Add(branch);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Solar Protegido",
            Cost = 200m,
            Price = 600m,
            StockControl = true,
            Status = "active"
        };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            PhysicalQuantity = 4m,
            AverageCost = 200m
        };
        db.StockBalances.Add(balance);
        await db.SaveChangesAsync();

        var handler = new GetTurnoverItemsQueryHandler(db);
        var query = new GetTurnoverItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            PeriodDays = 30,
            CanViewCosts = false // Sem permissão de custos
        };

        // Act
        var result = await handler.Handle(query, default);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Null(item.TotalCogs);
        Assert.Null(item.UnitCost);
        Assert.Null(item.CurrentStockValue);
        Assert.Equal(4m, item.PhysicalQuantity); // Dados quantitativos permanecem visíveis
    }

    [Fact]
    public async Task Turnover_CurvaAbc_ClassifiesByCumulativeShare_Accurately()
    {
        // Arrange
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Filial Matriz",
            Cnpj = "12.345.678/0001-90"
        };
        db.Branches.Add(branch);

        // Produto A: faturamento R$ 8.000 (80%)
        var pA = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Prod A", StockControl = true, Status = "active" };
        // Produto B: faturamento R$ 1.500 (15%)
        var pB = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Prod B", StockControl = true, Status = "active" };
        // Produto C: faturamento R$ 500 (5%)
        var pC = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Prod C", StockControl = true, Status = "active" };

        db.Products.AddRange(pA, pB, pC);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow.AddDays(-5),
            TotalAmount = 10000m
        };
        db.Sales.Add(sale);

        db.SaleItems.AddRange(
            new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = sale.Id, BranchId = branch.Id, ProductId = pA.Id, Quantity = 8m, LineTotal = 8000m, Sale = sale },
            new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = sale.Id, BranchId = branch.Id, ProductId = pB.Id, Quantity = 3m, LineTotal = 1500m, Sale = sale },
            new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = sale.Id, BranchId = branch.Id, ProductId = pC.Id, Quantity = 1m, LineTotal = 500m, Sale = sale }
        );

        await db.SaveChangesAsync();

        var handler = new GetTurnoverItemsQueryHandler(db);
        var query = new GetTurnoverItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            AbcCriterion = TurnoverConstants.AbcByRevenue,
            ThresholdA = 80m,
            ThresholdB = 95m
        };

        // Act
        var result = await handler.Handle(query, default);

        // Assert
        Assert.Equal(3, result.Count);
        var itemA = result.First(x => x.ProductId == pA.Id);
        var itemB = result.First(x => x.ProductId == pB.Id);
        var itemC = result.First(x => x.ProductId == pC.Id);

        Assert.Equal(TurnoverConstants.ClassA, itemA.AbcClass);
        Assert.Equal(TurnoverConstants.ClassB, itemB.AbcClass);
        Assert.Equal(TurnoverConstants.ClassC, itemC.AbcClass);
    }
}
