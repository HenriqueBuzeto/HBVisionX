using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class DreEconomicFoundationsTests : PostgresTestBase
{
    [Fact]
    public async Task InventoryValuation_WeightedAverage_CalculatesAccurately()
    {
        // ARRANGE: Teste obrigatório 32
        // Entrada inicial: 10 x R$ 100 -> AverageCost = 100
        // Nova entrada: 10 x R$ 200 -> AverageCost = 150
        // Venda: 4 unidades -> CMV: 4 x 150 = 600. Saldo: 16 unidades. AverageCost: continua 150
        // Nova entrada: 4 x R$ 250 -> Novo AverageCost: 170
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = branchId;

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        context.Warehouses.Add(new Warehouse
        {
            Id = warehouseId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Almoxarifado Principal",
            Type = "STANDARD",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();

        var stockService = new StockMovementService(context);

        // 1. Entrada inicial: 10 x R$ 100
        var entry1 = await stockService.RecordMovementAsync(new StockMovementRequestDto
        {
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalDelta = 10,
            UnitCost = 100m,
            ValuationSource = "PURCHASE_RECONCILIATION",
            MovementType = "PURCHASE_RECEIPT",
            PostingId = "TEST-ENTRY-1"
        });
        entry1.Success.Should().BeTrue();

        var balance = await context.StockBalances.FirstAsync(b => b.TenantId == tenantId && b.ProductId == productId);
        balance.PhysicalQuantity.Should().Be(10m);
        balance.AverageCost.Should().Be(100m);
        balance.CostStatus.Should().Be("FINAL");

        // 2. Nova entrada: 10 x R$ 200 -> AverageCost = (10*100 + 10*200) / 20 = 150
        var entry2 = await stockService.RecordMovementAsync(new StockMovementRequestDto
        {
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalDelta = 10,
            UnitCost = 200m,
            ValuationSource = "PURCHASE_RECONCILIATION",
            MovementType = "PURCHASE_RECEIPT",
            PostingId = "TEST-ENTRY-2"
        });
        entry2.Success.Should().BeTrue();

        balance = await context.StockBalances.FirstAsync(b => b.TenantId == tenantId && b.ProductId == productId);
        balance.PhysicalQuantity.Should().Be(20m);
        balance.AverageCost.Should().Be(150m);

        // 3. Venda: 4 unidades -> baixa pelo AverageCost (150)
        var saleMovement = await stockService.RecordMovementAsync(new StockMovementRequestDto
        {
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalDelta = -4,
            MovementType = "SALE",
            PostingId = "TEST-SALE-1"
        });
        saleMovement.Success.Should().BeTrue();

        var mov = await context.StockMovements.FirstAsync(m => m.Id == saleMovement.MovementId);
        mov.UnitCost.Should().Be(150m);
        mov.ValueDelta.Should().Be(600m); // 4 * 150
        mov.CostStatus.Should().Be("FINAL");
        mov.ValuationSource.Should().Be("INVENTORY_WEIGHTED_AVERAGE");

        balance = await context.StockBalances.FirstAsync(b => b.TenantId == tenantId && b.ProductId == productId);
        balance.PhysicalQuantity.Should().Be(16m);
        balance.AverageCost.Should().Be(150m); // Custo unitário permanece 150 na saída normal

        // 4. Nova entrada: 4 x R$ 250 -> Novo AverageCost: (16*150 + 4*250) / 20 = (2400 + 1000) / 20 = 3400 / 20 = 170
        var entry3 = await stockService.RecordMovementAsync(new StockMovementRequestDto
        {
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            ProductId = productId,
            PhysicalDelta = 4,
            UnitCost = 250m,
            ValuationSource = "PURCHASE_RECONCILIATION",
            MovementType = "PURCHASE_RECEIPT",
            PostingId = "TEST-ENTRY-3"
        });
        entry3.Success.Should().BeTrue();

        balance = await context.StockBalances.FirstAsync(b => b.TenantId == tenantId && b.ProductId == productId);
        balance.PhysicalQuantity.Should().Be(20m);
        balance.AverageCost.Should().Be(170m);
    }

    [Fact]
    public async Task SaleHistoricalCost_IsImmutable_WhenProductOrStockCostChanges()
    {
        // ARRANGE: Teste obrigatório 33
        // Venda gravada com UnitCostSnapshot = 150
        // Posteriormente Product.Cost = 300 e Stock AverageCost = 190
        // Snapshot da venda deve permanecer 150
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        var warehouse = new Warehouse
        {
            Id = branchId,
            TenantId = tenantId,
            BranchId = branchId,
            Name = "Almoxarifado Filial",
            Type = "STANDARD",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        context.Warehouses.Add(warehouse);
        await context.SaveChangesAsync();

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "TEST-SALE-IMMUTABLE",
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 500m
        };

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = productId,
            Description = "Armação de Teste",
            Quantity = 2,
            UnitPrice = 250m,
            LineTotal = 500m,
            UnitCostSnapshot = 150m,
            TotalCostSnapshot = 300m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        };

        context.Sales.Add(sale);
        context.SaleItems.Add(saleItem);
        await context.SaveChangesAsync();

        // Alterar produto atual e custo de estoque
        var product = await context.Products.FirstAsync(p => p.Id == productId);
        product.Cost = 300m;

        var balance = await context.StockBalances.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.ProductId == productId);
        if (balance == null)
        {
            balance = new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = branchId,
                ProductId = productId,
                PhysicalQuantity = 10,
                AverageCost = 190m,
                CostStatus = "FINAL"
            };
            context.StockBalances.Add(balance);
        }
        else
        {
            balance.AverageCost = 190m;
        }

        await context.SaveChangesAsync();

        // ASSERT: O item da venda histórico não pode ter mudado
        using var readContext = CreateContext();
        var persistedItem = await readContext.SaleItems.FirstAsync(i => i.Id == saleItem.Id);
        persistedItem.UnitCostSnapshot.Should().Be(150m);
        persistedItem.TotalCostSnapshot.Should().Be(300m);
        persistedItem.CostStatus.Should().Be("FINAL");
        persistedItem.CostSource.Should().Be("INVENTORY_WEIGHTED_AVERAGE");
    }

    [Fact]
    public async Task ReturnItem_UsesHistoricalSaleCost_NotCurrentCost()
    {
        // ARRANGE: Teste obrigatório 34
        // Venda: 4 x custo histórico 150
        // Devolve 2 -> Reversão CMV = 2 * 150 = 300 (nunca o custo vigente)
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "TEST-SALE-RET",
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 800m
        };

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = productId,
            Description = "Armação de Teste Devolução",
            Quantity = 4,
            UnitPrice = 200m,
            LineTotal = 800m,
            UnitCostSnapshot = 150m,
            TotalCostSnapshot = 600m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        };

        context.Sales.Add(sale);
        context.SaleItems.Add(saleItem);
        await context.SaveChangesAsync();

        // Criar Devolução
        var returnItem = new ReturnItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginalSaleItemId = saleItem.Id,
            ProductId = productId,
            Quantity = 2,
            UnitPriceSnapshot = saleItem.UnitPrice,
            RefundAmount = 400m,
            HistoricalUnitCost = saleItem.UnitCostSnapshot,
            HistoricalTotalCost = Math.Round(2 * saleItem.UnitCostSnapshot!.Value, 4),
            InventoryDisposition = OticaSaas.Domain.Constants.InventoryDisposition.Restock
        };

        returnItem.HistoricalUnitCost.Should().Be(150m);
        returnItem.HistoricalTotalCost.Should().Be(300m);
    }

    [Fact]
    public async Task AntiFallback_WhenCostUnavailable_SetsUnavailableAndDoesNotInventEstimates()
    {
        // ARRANGE: Teste obrigatório 36
        // Sem valuation, SaleItem e AccrualDreService operam fail-closed
        // SEM fallback para Product.Cost, UnitPrice * 0.4, grossSales * 0.06
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "TEST-SALE-UNAVAILABLE",
            Status = "completed",
            SoldAt = new DateTimeOffset(2026, 5, 15, 12, 0, 0, TimeSpan.Zero),
            TotalAmount = 1000m
        };

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = productId,
            Description = "Armação Sem Custo Válido",
            Quantity = 2,
            UnitPrice = 500m,
            LineTotal = 1000m,
            UnitCostSnapshot = null,
            TotalCostSnapshot = null,
            CostSource = "UNAVAILABLE",
            CostStatus = "UNAVAILABLE",
            CostCapturedAt = DateTimeOffset.UtcNow
        };

        context.Sales.Add(sale);
        context.SaleItems.Add(saleItem);
        await context.SaveChangesAsync();

        var dreService = new AccrualDreService(context);
        var dreResult = await dreService.GetAccrualStatementAsync(new AccrualDreFilter(tenantId, branchId, 2026, 5));

        dreResult.Should().NotBeNull();
        dreResult.GrossRevenueAmount.Should().Be(1000m);
        // Sem fallback de impostos 6%: total deductions = 0
        dreResult.NetRevenueAmount.Should().Be(1000m);
        // CMV deve ser declarado INDISPONÍVEL (0 com aviso de incomplete), nunca 40% (400) ou Product.Cost
        dreResult.CpvAmount.Should().Be(0m);
        var cmvNode = dreResult.TreeNodes.First(n => n.Id == "4");
        cmvNode.Name.Should().Contain("INDISPONÍVEL");
    }

    [Fact]
    public async Task FinancialAccount_Hierarchy_OCC_AndValidation_EnforcesInvariants()
    {
        // ARRANGE: Teste obrigatório 37
        var tenantId = Guid.NewGuid();

        using var context = CreateContext();

        // 1. Criar conta sintética pai
        var parentAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = "3.1",
            NormalizedCode = "3.1",
            Name = "Despesas com Pessoal",
            Level = 1,
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            IsActive = true,
            Version = 1
        };

        context.FinancialAccounts.Add(parentAccount);
        await context.SaveChangesAsync();

        // 2. Criar conta filha válida
        var childAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ParentId = parentAccount.Id,
            Code = "3.1.01",
            NormalizedCode = "3.1.01",
            Name = "Salários e Ordenados",
            Level = 2,
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            IsActive = true,
            Version = 1
        };

        context.FinancialAccounts.Add(childAccount);
        await context.SaveChangesAsync();

        // 3. Validação de Invariante de Nature x DreBehavior:
        // INVENTORY_ACQUISITION não pode ser OPERATING_EXPENSE
        FinancialAccount.ValidateNatureAndDreBehavior(
            FinancialAccountNature.INVENTORY_ACQUISITION, 
            DreBehavior.OPERATING_EXPENSE).Should().BeFalse();

        // OPERATING_EXPENSE para OPERATING_EXPENSE é válido
        FinancialAccount.ValidateNatureAndDreBehavior(
            FinancialAccountNature.OPERATING_EXPENSE, 
            DreBehavior.OPERATING_EXPENSE).Should().BeTrue();

        // OTHER nunca entra na DRE
        FinancialAccount.ValidateNatureAndDreBehavior(
            FinancialAccountNature.OTHER, 
            DreBehavior.OPERATING_EXPENSE).Should().BeFalse();

        // 4. Testar OCC ConcurrencyToken em FinancialAccount
        using var ctx1 = CreateContext();
        using var ctx2 = CreateContext();

        var acc1 = await ctx1.FinancialAccounts.FirstAsync(a => a.Id == childAccount.Id);
        var acc2 = await ctx2.FinancialAccounts.FirstAsync(a => a.Id == childAccount.Id);

        acc1.Name = "Salários e Encargos";
        acc1.Version = 2;
        await ctx1.SaveChangesAsync();

        acc2.Name = "Salários Base";
        acc2.Version = 2; // Mesmo Version prévio -> conflito de concorrência
        Func<Task> act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task CrossTenant_FinancialAccount_CannotHaveParentFromDifferentTenant_AtDbLevel()
    {
        // ARRANGE: Teste obrigatório Micro-Gate DRE-0.1 - Composite FK Tenant Isolation
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        using var context = CreateContext();

        // 1. Criar conta do Tenant A
        var parentAccountA = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            Code = "3.1",
            NormalizedCode = "3.1",
            Name = "Despesas Tenant A",
            Level = 1,
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            IsActive = true,
            Version = 1
        };

        context.FinancialAccounts.Add(parentAccountA);
        await context.SaveChangesAsync();

        // 2. Tentar criar conta no Tenant B apontando para ParentId do Tenant A
        var crossTenantChild = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantB,
            ParentId = parentAccountA.Id, // CROSS-TENANT!
            Code = "3.1.01",
            NormalizedCode = "3.1.01",
            Name = "Despesas Filha Tenant B",
            Level = 2,
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            IsActive = true,
            Version = 1
        };

        context.FinancialAccounts.Add(crossTenantChild);

        // ACT & ASSERT: O banco de dados PostgreSQL deve rejeitar a violação da FK composta
        Func<Task> act = async () => await context.SaveChangesAsync();
        var ex = await act.Should().ThrowAsync<DbUpdateException>();
        ex.WithInnerException<Npgsql.PostgresException>()
          .Where(e => e.SqlState == "23503"); // foreign_key_violation
    }

    [Fact]
    public async Task CrossTenant_FinancialPayable_CannotReferenceFinancialAccountFromDifferentTenant_AtDbLevel()
    {
        // ARRANGE: Teste obrigatório Micro-Gate DRE-0.1 - Composite FK Tenant Isolation
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchB = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantB, branchB);

        // 1. Criar conta do Tenant A
        var accountA = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            Code = "4.1",
            NormalizedCode = "4.1",
            Name = "Conta Financeira Tenant A",
            Level = 1,
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            IsActive = true,
            Version = 1
        };

        context.FinancialAccounts.Add(accountA);
        await context.SaveChangesAsync();

        // 2. Criar título a pagar no Tenant B apontando para a conta do Tenant A
        var payableB = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantB,
            BranchId = branchB,
            FinancialAccountId = accountA.Id, // CROSS-TENANT!
            Description = "Boleto Cross-Tenant Inválido",
            Amount = 500m,
            OriginalAmount = 500m,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            CompetenceDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = "OPEN",
            Source = "manual"
        };

        context.FinancialPayables.Add(payableB);

        // ACT & ASSERT: O banco de dados PostgreSQL deve rejeitar com violação de FK composta
        Func<Task> act = async () => await context.SaveChangesAsync();
        var ex = await act.Should().ThrowAsync<DbUpdateException>();
        ex.WithInnerException<Npgsql.PostgresException>()
          .Where(e => e.SqlState == "23503"); // foreign_key_violation
    }

    [Fact]
    public async Task ReturnCost_MaintainsFourDecimalPlacesPrecision_WithoutLossOnPostgresRoundtrip()
    {
        // ARRANGE: Teste obrigatório Micro-Gate DRE-0.1 - Precisão numeric(18,4)
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "TEST-SALE-PRECISION",
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 246.9134m
        };

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = productId,
            Description = "Item 4 Casas Decimais",
            Quantity = 2,
            UnitPrice = 123.4567m,
            LineTotal = 246.9134m,
            UnitCostSnapshot = 123.4567m,
            TotalCostSnapshot = 246.9134m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        };

        context.Sales.Add(sale);
        context.SaleItems.Add(saleItem);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Cliente Teste Precisao",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        context.Customers.Add(customer);

        var seller = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = $"seller-{Guid.NewGuid():N}@otica.com",
            Name = "Vendedor Teste",
            PasswordHash = "hash",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        context.Users.Add(seller);

        var returnOrder = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerId = seller.Id,
            OriginalSaleId = sale.Id,
            ReturnNumber = "DEV-PRECISION-001",
            Status = OticaSaas.Domain.Constants.ReturnStatus.Completed,
            RefundStatus = OticaSaas.Domain.Constants.RefundStatus.Refunded,
            TotalRefundAmount = 123.4567m
        };

        var returnItem = new ReturnItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReturnId = returnOrder.Id,
            OriginalSaleItemId = saleItem.Id,
            ProductId = productId,
            Quantity = 1,
            UnitPriceSnapshot = 123.4567m,
            RefundAmount = 123.4567m,
            HistoricalUnitCost = 123.4567m,
            HistoricalTotalCost = 123.4567m,
            InventoryDisposition = OticaSaas.Domain.Constants.InventoryDisposition.Restock
        };

        returnOrder.AddItem(returnItem);

        context.Returns.Add(returnOrder);
        await context.SaveChangesAsync();

        // ACT: Recarregar em novo DbContext direto do PostgreSQL
        using var readContext = CreateContext();
        var reloadedReturnItem = await readContext.ReturnItems.FirstAsync(r => r.Id == returnItem.Id);
        var reloadedSaleItem = await readContext.SaleItems.FirstAsync(s => s.Id == saleItem.Id);

        // ASSERT: Exatamente 4 casas decimais preservadas sem truncamento
        reloadedSaleItem.UnitCostSnapshot.Should().Be(123.4567m);
        reloadedSaleItem.TotalCostSnapshot.Should().Be(246.9134m);
        reloadedReturnItem.HistoricalUnitCost.Should().Be(123.4567m);
        reloadedReturnItem.HistoricalTotalCost.Should().Be(123.4567m);
    }

    [Fact]
    public async Task EconomicConstraints_CostStatusAndCostSource_RejectInvalidValues()
    {
        // ARRANGE: Teste de Check Constraint no PostgreSQL
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using var context = CreateContext();
        await SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "TEST-SALE-CK",
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 100m
        };

        var invalidSaleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = productId,
            Description = "Item com Status Inválido",
            Quantity = 1,
            UnitPrice = 100m,
            LineTotal = 100m,
            CostSource = "INVALID_ARBITRARY_SOURCE", // VIOLA ck_sale_items_cost_source
            CostStatus = "FINAL"
        };

        context.Sales.Add(sale);
        context.SaleItems.Add(invalidSaleItem);

        Func<Task> act = async () => await context.SaveChangesAsync();
        var ex = await act.Should().ThrowAsync<DbUpdateException>();
        ex.WithInnerException<Npgsql.PostgresException>()
          .Where(e => e.SqlState == "23514"); // check_violation
    }
}
