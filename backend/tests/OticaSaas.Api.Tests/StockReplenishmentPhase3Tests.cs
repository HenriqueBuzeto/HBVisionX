using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Commands.Replenishment;
using OticaSaas.Application.Features.Stock.Queries.Replenishment;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class StockReplenishmentPhase3Tests
{
    private AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"Replenishment_Db_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task UpsertReplenishmentPolicy_ShouldCreatePolicy_WithOccVersion1()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var handler = new UpsertReplenishmentPolicyCommandHandler(context);
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var dto = new UpsertReplenishmentPolicyDto(
            branchId,
            null,
            productId,
            null,
            "MIN_MAX",
            MinimumStock: 10,
            MaximumStock: 30,
            SafetyStock: 5,
            ReorderPoint: 15,
            LeadTimeDays: 7,
            ReviewPeriodDays: 30,
            MinLotSize: 5,
            MultipleLotSize: 5,
            PreferredSupplierId: null,
            Notes: "Politica de teste",
            ExpectedVersion: null
        );

        // Act
        var result = await handler.Handle(new UpsertReplenishmentPolicyCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = dto
        }, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Version);
        Assert.Equal(10, result.MinimumStock);
        Assert.Equal(30, result.MaximumStock);

        // Atualização com OCC correto
        var updateDto = dto with { MaximumStock = 40, ExpectedVersion = 1 };
        var updatedResult = await handler.Handle(new UpsertReplenishmentPolicyCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = updateDto
        }, CancellationToken.None);

        Assert.Equal(2, updatedResult.Version);
        Assert.Equal(40, updatedResult.MaximumStock);
    }

    [Fact]
    public async Task UpsertReplenishmentPolicy_ShouldThrowConcurrencyException_WhenVersionMismatches()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var handler = new UpsertReplenishmentPolicyCommandHandler(context);
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var initialDto = new UpsertReplenishmentPolicyDto(
            branchId, null, productId, null, "MIN_MAX",
            MinimumStock: 5, MaximumStock: 20, SafetyStock: 2, ReorderPoint: 7,
            LeadTimeDays: 7, ReviewPeriodDays: 30, MinLotSize: 1, MultipleLotSize: 1,
            PreferredSupplierId: null, Notes: null, ExpectedVersion: null
        );

        await handler.Handle(new UpsertReplenishmentPolicyCommand { TenantId = tenantId, UserId = userId, Dto = initialDto }, CancellationToken.None);

        // Act & Assert com versão obsoleta
        var conflictDto = initialDto with { MinimumStock = 8, ExpectedVersion = 99 };
        await Assert.ThrowsAsync<OticaSaas.Application.Common.Exceptions.ConcurrencyException>(() =>
            handler.Handle(new UpsertReplenishmentPolicyCommand { TenantId = tenantId, UserId = userId, Dto = conflictDto }, CancellationToken.None));
    }

    [Fact]
    public async Task GetReplenishmentItems_ShouldCalculateMinMax_AndStockout_Accurately()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Matriz", Cnpj = "12.345.678/0001-90" };
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação RayBan Clubmaster", Sku = "RB-3016", StockControl = true, Cost = 250m };
        var policy = new ReplenishmentPolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            Method = "MIN_MAX",
            MinimumStock = 5,
            MaximumStock = 15,
            SafetyStock = 3,
            MinLotSize = 2,
            MultipleLotSize = 2,
            IsActive = true
        };

        // Saldo Físico = 2 (Abaixo do mínimo de 5)
        var balance = new StockBalance
        {
            TenantId = tenantId,
            BranchId = branch.Id,
            ProductId = product.Id,
            PhysicalQuantity = 2,
            ReservedQuantity = 0,
            BlockedQuantity = 0,
            QuarantineQuantity = 0
        };

        context.Branches.Add(branch);
        context.Products.Add(product);
        context.ReplenishmentPolicies.Add(policy);
        context.StockBalances.Add(balance);
        await context.SaveChangesAsync();

        var queryHandler = new GetReplenishmentItemsQueryHandler(context);

        // Act
        var result = await queryHandler.Handle(new GetReplenishmentItemsQuery
        {
            TenantId = tenantId,
            BranchId = branch.Id
        }, CancellationToken.None);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Equal(ReplenishmentConstants.StockStatusBelowMinimum, item.StockStatus);
        Assert.Equal(2, item.AvailableQuantity);
        Assert.Equal(2, item.ProjectedQuantity);
        // Sugestão para atingir 15 a partir de 2 = 13 -> ajustado para múltiplo de 2 (>= 13) = 14
        Assert.Equal(14, item.SuggestedQuantity);
        Assert.Equal(ReplenishmentConstants.SuggestionTypeBuy, item.SuggestionType);
    }

    [Fact]
    public async Task MultiBranch_ShouldSuggestTransfer_WhenSameCompanyHasSurplus()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        // Mesma raiz de CNPJ: 12345678
        var matriz = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Matriz", Cnpj = "12.345.678/0001-90" };
        var filial2 = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Filial Shopping", Cnpj = "12.345.678/0002-71" };

        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Lente Kodak City", Sku = "KODAK-CITY", StockControl = true };

        // Filial 2 precisa repor
        var policy = new ReplenishmentPolicy
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = filial2.Id,
            ProductId = product.Id,
            Method = "MIN_MAX",
            MinimumStock = 5,
            MaximumStock = 10,
            MinLotSize = 1,
            MultipleLotSize = 1,
            IsActive = true
        };

        var balanceFilial2 = new StockBalance
        {
            TenantId = tenantId,
            BranchId = filial2.Id,
            ProductId = product.Id,
            PhysicalQuantity = 1
        };

        // Matriz tem sobra (10 un)
        var balanceMatriz = new StockBalance
        {
            TenantId = tenantId,
            BranchId = matriz.Id,
            ProductId = product.Id,
            PhysicalQuantity = 10
        };

        context.Branches.AddRange(matriz, filial2);
        context.Products.Add(product);
        context.ReplenishmentPolicies.Add(policy);
        context.StockBalances.AddRange(balanceFilial2, balanceMatriz);
        await context.SaveChangesAsync();

        var queryHandler = new GetReplenishmentItemsQueryHandler(context);

        // Act
        var result = await queryHandler.Handle(new GetReplenishmentItemsQuery
        {
            TenantId = tenantId,
            BranchId = filial2.Id
        }, CancellationToken.None);

        // Assert
        Assert.Single(result);
        var item = result[0];
        Assert.Equal(ReplenishmentConstants.SuggestionTypeTransfer, item.SuggestionType);
        Assert.Single(item.OtherBranchesAvailability);
        Assert.True(item.OtherBranchesAvailability[0].IsSameCompany);
        Assert.True(item.OtherBranchesAvailability[0].ExcessQuantity > 0);
    }

    [Fact]
    public async Task ApproveSuggestion_Buy_ShouldCreateDraftPurchaseOrder()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Loja Centro" };
        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Essilor Brasil" };
        var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação Oakley", Cost = 300m };

        context.Branches.Add(branch);
        context.Suppliers.Add(supplier);
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var handler = new ApproveReplenishmentSuggestionCommandHandler(context);
        var userId = Guid.NewGuid();

        // Act
        var decision = await handler.Handle(new ApproveReplenishmentSuggestionCommand
        {
            TenantId = tenantId,
            UserId = userId,
            Dto = new ApproveReplenishmentSuggestionDto(
                branch.Id,
                product.Id,
                "BUY",
                Quantity: 10,
                PreferredSupplierId: supplier.Id,
                SourceBranchId: null,
                Notes: "Aprovado compra de 10 unidades"
            )
        }, CancellationToken.None);

        // Assert
        Assert.NotNull(decision);
        Assert.Equal("APPROVED", decision.Status);
        Assert.NotNull(decision.GeneratedPurchaseOrderId);

        var po = await context.PurchaseOrders.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == decision.GeneratedPurchaseOrderId);
        Assert.NotNull(po);
        Assert.Equal(PurchaseOrderStatus.Draft, po.Status);
        Assert.Single(po.Items);
        Assert.Equal(10, po.Items.First().QuantityOrdered);
        Assert.Equal(3000m, po.TotalAmount);
    }
}
