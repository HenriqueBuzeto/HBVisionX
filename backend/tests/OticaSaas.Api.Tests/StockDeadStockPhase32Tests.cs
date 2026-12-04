using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Commands.DeadStock;
using OticaSaas.Application.Features.Stock.Queries.DeadStock;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class StockDeadStockPhase32Tests
{
    private AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"DeadStock_Db_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetDeadStock_ShouldDistinguish_NeverSold_From_RecentNoHistory()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Loja Centro", Cnpj = "12.345.678/0001-90" };

        // Produto A: Criado há 15 dias (Recente sem histórico)
        var productRecent = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação Prada Recente",
            Sku = "PRADA-NEW",
            StockControl = true,
            Cost = 500m,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-15)
        };

        // Produto B: Criado há 120 dias e sem vendas (Nunca Vendido com mais de 90 dias)
        var productOldNeverSold = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Solar Gucci Parado",
            Sku = "GUCCI-OLD",
            StockControl = true,
            Cost = 600m,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-120)
        };

        var balanceRecent = new StockBalance { TenantId = tenantId, BranchId = branch.Id, ProductId = productRecent.Id, PhysicalQuantity = 2 };
        var balanceOld = new StockBalance { TenantId = tenantId, BranchId = branch.Id, ProductId = productOldNeverSold.Id, PhysicalQuantity = 3 };

        context.Branches.Add(branch);
        context.Products.AddRange(productRecent, productOldNeverSold);
        context.StockBalances.AddRange(balanceRecent, balanceOld);
        await context.SaveChangesAsync();

        var handler = new GetDeadStockItemsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetDeadStockItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            OnlyWithStock = true,
            CanViewCosts = true
        }, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);

        var recentItem = result.First(r => r.ProductId == productRecent.Id);
        Assert.Equal(DeadStockConstants.SituationRecentNoHistory, recentItem.Situation);
        Assert.True(recentItem.NeverSold);
        Assert.True(recentItem.DaysInInventory <= 30);

        var oldItem = result.First(r => r.ProductId == productOldNeverSold.Id);
        Assert.Equal(DeadStockConstants.SituationNeverSold, oldItem.Situation);
        Assert.True(oldItem.NeverSold);
        Assert.True(oldItem.DaysInInventory >= 90);
    }

    [Fact]
    public async Task GetDeadStock_Transfer_DoesNotResetLastSaleDate()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Loja Matriz", Cnpj = "12.345.678/0001-90" };
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação RayBan RB5154", Sku = "RB-5154", StockControl = true, Cost = 200m };

        // Venda há 190 dias
        var saleDate = DateTimeOffset.UtcNow.AddDays(-190);
        var sale = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, Status = "completed", SoldAt = saleDate };
        var saleItem = new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = sale.Id, BranchId = branch.Id, ProductId = product.Id, Quantity = 1 };

        // Transferência recente de estoque (ontem)
        var recentTransferMovement = new StockMovement
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            MovementType = StockMovementTypes.TransferIn,
            Status = "posted",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        var balance = new StockBalance { TenantId = tenantId, BranchId = branch.Id, ProductId = product.Id, PhysicalQuantity = 2 };

        context.Branches.Add(branch);
        context.Products.Add(product);
        context.Sales.Add(sale);
        context.SaleItems.Add(saleItem);
        context.StockMovements.Add(recentTransferMovement);
        context.StockBalances.Add(balance);
        await context.SaveChangesAsync();

        var handler = new GetDeadStockItemsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetDeadStockItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            OnlyWithStock = true,
            CanViewCosts = true
        }, CancellationToken.None);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Equal(DeadStockConstants.SituationDeadStock, item.Situation);
        Assert.Equal(190, item.DaysSinceLastSale);
        Assert.Equal(1, item.DaysSinceLastMovement);
        // A transferência física recente NÃO zerou os 190 dias sem venda
        Assert.True(item.DaysSinceLastSale > 180);
    }

    [Fact]
    public async Task GetDeadStock_ShouldIdentifyRedistributionOpportunity_ForSameCompanyBranches()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        // Mesma empresa: raiz 12345678
        var filialOrigem = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Shopping", Cnpj = "12.345.678/0001-90" };
        var filialDestino = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Centro", Cnpj = "12.345.678/0002-71" };

        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação Oakley Pitchman", Sku = "OX-8096", StockControl = true, Cost = 350m };

        // Filial Origem: parado há 100 dias, tem 5 unidades disponíveis (política de mínimo = 1, máximo = 2)
        var policyOrigem = new ReplenishmentPolicy
        {
            TenantId = tenantId,
            BranchId = filialOrigem.Id,
            ProductId = product.Id,
            MinimumStock = 1,
            MaximumStock = 2,
            IsActive = true
        };
        var balanceOrigem = new StockBalance
        {
            TenantId = tenantId,
            BranchId = filialOrigem.Id,
            ProductId = product.Id,
            PhysicalQuantity = 5,
            ReservedQuantity = 0
        };

        // Filial Destino: zerada, com mínimo de 2 e vendas recentes nos últimos 30 dias
        var policyDestino = new ReplenishmentPolicy
        {
            TenantId = tenantId,
            BranchId = filialDestino.Id,
            ProductId = product.Id,
            MinimumStock = 2,
            MaximumStock = 5,
            IsActive = true
        };
        var balanceDestino = new StockBalance
        {
            TenantId = tenantId,
            BranchId = filialDestino.Id,
            ProductId = product.Id,
            PhysicalQuantity = 0
        };

        // Venda recente no destino
        var recentSale = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = filialDestino.Id, Status = "completed", SoldAt = DateTimeOffset.UtcNow.AddDays(-5) };
        var recentSaleItem = new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = recentSale.Id, BranchId = filialDestino.Id, ProductId = product.Id, Quantity = 2 };

        // Venda antiga na origem (100 dias atrás)
        var oldSale = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = filialOrigem.Id, Status = "completed", SoldAt = DateTimeOffset.UtcNow.AddDays(-100) };
        var oldSaleItem = new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, SaleId = oldSale.Id, BranchId = filialOrigem.Id, ProductId = product.Id, Quantity = 1 };

        context.Branches.AddRange(filialOrigem, filialDestino);
        context.Products.Add(product);
        context.ReplenishmentPolicies.AddRange(policyOrigem, policyDestino);
        context.StockBalances.AddRange(balanceOrigem, balanceDestino);
        context.Sales.AddRange(recentSale, oldSale);
        context.SaleItems.AddRange(recentSaleItem, oldSaleItem);
        await context.SaveChangesAsync();

        var handler = new GetDeadStockItemsQueryHandler(context);

        // Act
        var result = await handler.Handle(new GetDeadStockItemsQuery
        {
            TenantId = tenantId,
            BranchId = filialOrigem.Id,
            OnlyWithStock = true,
            CanViewCosts = true
        }, CancellationToken.None);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.NotEmpty(item.RedistributionOpportunities);

        var opp = item.RedistributionOpportunities[0];
        Assert.Equal(filialDestino.Id, opp.TargetBranchId);
        Assert.True(opp.IsSameCompany);
        Assert.Equal(StockTransferConstants.ClassificationSameOwnerTransfer, opp.LegalClassification);
        Assert.True(opp.SuggestedTransferQuantity > 0);
    }

    [Fact]
    public async Task RequestRedistribution_ShouldBlock_WhenBranchesHaveDifferentCnpjRoots()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        // Empresas diferentes: raízes 11111111 vs 22222222
        var filialOrigem = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ótica A", Cnpj = "11.111.111/0001-91" };
        var filialDestino = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ótica B", Cnpj = "22.222.222/0001-82" };
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação Persol", Cost = 400m };

        var balanceOrigem = new StockBalance { TenantId = tenantId, BranchId = filialOrigem.Id, ProductId = product.Id, PhysicalQuantity = 5 };

        context.Branches.AddRange(filialOrigem, filialDestino);
        context.Products.Add(product);
        context.StockBalances.Add(balanceOrigem);
        await context.SaveChangesAsync();

        var handler = new RequestRedistributionCommandHandler(context);
        var userId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsAsync<OticaSaas.Application.Common.Exceptions.ValidationException>(() =>
            handler.Handle(new RequestRedistributionCommand
            {
                TenantId = tenantId,
                UserId = userId,
                Dto = new RequestRedistributionDto(
                    product.Id,
                    filialOrigem.Id,
                    filialDestino.Id,
                    Quantity: 2,
                    Justification: "Tentativa de remanejamento entre empresas diferentes"
                )
            }, CancellationToken.None));
    }
}
