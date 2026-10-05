using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class DreStatementServiceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public DreStatementServiceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task HistoricalCOGS_UsesFreezedSnapshot_NotCurrentProductOrStockBalanceCost()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação de Titânio Teste",
            Sku = "TITAN-001",
            Price = 1000m,
            Cost = 300m // Custo cadastral posterior alterado para 300
        };
        context.Products.Add(product);

        // Venda antiga com snapshot congelado em 150/unidade e 600 total (4 unidades)
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "VND-HIST-001",
            Status = "completed",
            SubtotalAmount = 4000m,
            DiscountAmount = 0m,
            TotalAmount = 4000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 10, 10, 0, 0, TimeSpan.Zero)
        };
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = product.Id,
            Description = "Armação de Titânio",
            Quantity = 4,
            UnitPrice = 1000m,
            LineTotal = 4000m,
            UnitCostSnapshot = 150m,
            TotalCostSnapshot = 600m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        });
        context.Sales.Add(sale);

        // StockBalance com custo médio alterado posteriormente para 190
        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            WarehouseId = Guid.Empty,
            ProductId = product.Id,
            PhysicalQuantity = 10,
            ReservedQuantity = 0,
            AverageCost = 190m,
            CostStatus = "FINAL",
            CostUpdatedAt = DateTimeOffset.UtcNow
        };
        context.StockBalances.Add(balance);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.NotNull(result);
        Assert.Equal(600m, result.Summary.Cogs); // Deve ser exatamente 600, NUNCA 4 x 300 (1200) nem 4 x 190 (760)
        Assert.Equal(4000m, result.Summary.GrossRevenue);
        Assert.Equal(3400m, result.Summary.GrossProfit); // 4000 - 600 = 3400
    }

    [Fact]
    public async Task ReturnCostReversal_AdjustsCOGS_UsingOriginalHistoricalCost()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Lente Multifocal",
            Sku = "LENT-002",
            Price = 500m,
            Cost = 450m
        };
        context.Products.Add(product);

        // Venda de 4 unidades com custo 150 (Total = 600)
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "VND-RET-001",
            Status = "completed",
            SubtotalAmount = 2000m,
            DiscountAmount = 0m,
            TotalAmount = 2000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 5, 10, 0, 0, TimeSpan.Zero)
        };
        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = product.Id,
            Description = "Lente Multifocal",
            Quantity = 4,
            UnitPrice = 500m,
            LineTotal = 2000m,
            UnitCostSnapshot = 150m,
            TotalCostSnapshot = 600m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        };
        sale.Items.Add(saleItem);
        context.Sales.Add(sale);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Cliente Teste Devolução",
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

        // Devolução aprovada de 2 unidades com custo histórico derivado da venda = 150 (Total histórico revertido = 300)
        var ret = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerId = seller.Id,
            OriginalSaleId = sale.Id,
            ReturnNumber = "DEV-001",
            Status = ReturnStatus.Approved,
            TotalRefundAmount = 1000m,
            CreatedAt = new DateTimeOffset(now.Year, now.Month, 12, 14, 0, 0, TimeSpan.Zero)
        };
        ret.AddItem(new ReturnItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReturnId = ret.Id,
            OriginalSaleItemId = saleItem.Id,
            ProductId = product.Id,
            Quantity = 2,
            UnitPriceSnapshot = 500m,
            RefundAmount = 1000m,
            HistoricalUnitCost = 150m,
            HistoricalTotalCost = 300m
        });
        context.Returns.Add(ret);

        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(2000m, result.Summary.GrossRevenue);
        Assert.Equal(1000m, result.Summary.Deductions);
        Assert.Equal(1000m, result.Summary.NetRevenue); // 2000 - 1000 = 1000
        Assert.Equal(300m, result.Summary.Cogs); // 600 (venda) - 300 (devolução) = 300
        Assert.Equal(700m, result.Summary.GrossProfit); // 1000 - 300 = 700
    }

    [Fact]
    public async Task OperatingExpenses_IncludesOperatingAccounts_ExcludesInventoryAndCapex()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        // Contas do plano de contas
        var aluguelAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = "3.1.01",
            NormalizedCode = "3101",
            Name = "Aluguel Predial",
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            Level = 3,
            IsActive = true
        };
        var estoqueAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = "1.1.05",
            NormalizedCode = "1105",
            Name = "Compra de Mercadorias para Revenda",
            Nature = FinancialAccountNature.INVENTORY_ACQUISITION,
            DreBehavior = DreBehavior.NON_DRE,
            Level = 3,
            IsActive = true
        };
        var capexAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = "1.3.01",
            NormalizedCode = "1301",
            Name = "Aquisição de Máquinas e Equipamentos (CAPEX)",
            Nature = FinancialAccountNature.CAPEX,
            DreBehavior = DreBehavior.NON_DRE,
            Level = 3,
            IsActive = true
        };
        context.FinancialAccounts.AddRange(aluguelAccount, estoqueAccount, capexAccount);

        var dateCompetence = new DateOnly(now.Year, now.Month, 10);

        // Título de despesa operacional: R$ 5.000
        var payableAluguel = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAG-001",
            Description = "Aluguel Filial Centro",
            Amount = 5000m,
            OriginalAmount = 5000m,
            CompetenceDate = dateCompetence,
            IssueDate = dateCompetence,
            DueDate = dateCompetence.AddDays(5),
            FinancialAccountId = aluguelAccount.Id,
            Status = "OPEN"
        };

        // Título de compra de estoque: R$ 20.000 (Não entra na DRE como despesa operacional)
        var payableEstoque = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAG-002",
            Description = "NF Fornecedor Armações",
            Amount = 20000m,
            OriginalAmount = 20000m,
            CompetenceDate = dateCompetence,
            IssueDate = dateCompetence,
            DueDate = dateCompetence.AddDays(30),
            FinancialAccountId = estoqueAccount.Id,
            Status = "OPEN"
        };

        // Título CAPEX: R$ 15.000 (Não entra na DRE como despesa operacional)
        var payableCapex = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAG-003",
            Description = "Lensômetro Computadorizado",
            Amount = 15000m,
            OriginalAmount = 15000m,
            CompetenceDate = dateCompetence,
            IssueDate = dateCompetence,
            DueDate = dateCompetence.AddDays(15),
            FinancialAccountId = capexAccount.Id,
            Status = "OPEN"
        };

        context.FinancialPayables.AddRange(payableAluguel, payableEstoque, payableCapex);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(5000m, result.Summary.OperatingExpenses); // Apenas os R$ 5.000 de Aluguel
    }

    [Fact]
    public async Task UnclassifiedPayable_DoesNotEnterOperatingExpenses_AndFlagsCoveragePartial()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var dateCompetence = new DateOnly(now.Year, now.Month, 15);

        // Título a pagar SEM plano de contas (FinancialAccountId = null)
        var payableUnclassified = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAG-UNCLASS-001",
            Description = "Serviço Avulso Sem Conta",
            Amount = 1200m,
            OriginalAmount = 1200m,
            CompetenceDate = dateCompetence,
            IssueDate = dateCompetence,
            DueDate = dateCompetence,
            FinancialAccountId = null,
            Status = "OPEN"
        };
        context.FinancialPayables.Add(payableUnclassified);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(0m, result.Summary.OperatingExpenses); // Não entra arbitrariamente
        Assert.Equal(1, result.Coverage.UnclassifiedPayablesCount);
        Assert.Equal(1200m, result.Coverage.UnclassifiedPayablesAmount);
        Assert.Equal("PARTIAL", result.Coverage.OverallStatus);
        Assert.Contains(result.Coverage.IncompleteReasons, r => r.Contains("UNCLASSIFIED_PAYABLES"));
    }

    [Fact]
    public async Task LegacySale_WithUnavailableCost_ReportsPartialCoverageAndDoesNotFabricateCogs()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Óculos Legado",
            Sku = "LEG-001",
            Price = 800m,
            Cost = 350m // Custo cadastral presente, mas NÃO deve ser usado como fallback
        };
        context.Products.Add(product);

        // Venda antiga com CostStatus = UNAVAILABLE
        var legacySale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "VND-LEG-001",
            Status = "completed",
            SubtotalAmount = 800m,
            TotalAmount = 800m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 2, 10, 0, 0, TimeSpan.Zero)
        };
        legacySale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = legacySale.Id,
            ProductId = product.Id,
            Description = "Óculos Legado",
            Quantity = 1,
            UnitPrice = 800m,
            LineTotal = 800m,
            UnitCostSnapshot = null,
            TotalCostSnapshot = null,
            CostSource = "UNAVAILABLE",
            CostStatus = "UNAVAILABLE"
        });
        context.Sales.Add(legacySale);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(800m, result.Summary.GrossRevenue);
        Assert.Equal(1, result.Coverage.SalesItemsUnavailableCost);
        Assert.Equal(0m, result.Coverage.CostCoveragePercent);
        Assert.Equal("UNAVAILABLE", result.Coverage.OverallStatus);
        Assert.Contains(result.Coverage.IncompleteReasons, r => r.Contains("HISTORICAL_COGS_INCOMPLETE"));
    }

    [Fact]
    public async Task ZeroVsNull_DistinguishesRealZeroFromUnavailableData()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        // Nenhuma venda e nenhuma despesa cadastrada
        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        // Receita real do período sem vendas é 0
        Assert.Equal(0m, result.Summary.GrossRevenue);
        Assert.Equal(0m, result.Summary.NetRevenue);

        // Linha de Tributos deve ser explicitamente null / UNAVAILABLE (nunca R$ 0,00 fingido)
        var taxesLine = result.Sections
            .SelectMany(s => s.Lines)
            .FirstOrDefault(l => l.Code == "2.3");

        Assert.NotNull(taxesLine);
        Assert.Null(taxesLine.Value);
        Assert.Equal("UNAVAILABLE", taxesLine.Status);
    }

    [Fact]
    public async Task DataScope_UserCannotSeeDataFromUnauthorizedBranch()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchA);
        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchB);

        // Venda na Filial A: R$ 500
        var saleA = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchA,
            SaleNumber = "VND-BR-A",
            Status = "completed",
            SubtotalAmount = 500m,
            TotalAmount = 500m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 10, 10, 0, 0, TimeSpan.Zero)
        };
        context.Sales.Add(saleA);

        // Venda na Filial B: R$ 3.000
        var saleB = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchB,
            SaleNumber = "VND-BR-B",
            Status = "completed",
            SubtotalAmount = 3000m,
            TotalAmount = 3000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 10, 10, 0, 0, TimeSpan.Zero)
        };
        context.Sales.Add(saleB);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);

        // Usuário com escopo apenas para Filial A
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchA,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(500m, result.Summary.GrossRevenue); // Somente Filial A, NUNCA Filial B (3000)
    }

    [Fact]
    public async Task CrossTenant_QueriesCannotSeeDataFromAnotherTenant()
    {
        using var context = _fixture.CreateContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantA, branchA);
        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantB, branchB);

        var saleA = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            BranchId = branchA,
            SaleNumber = "VND-T-A",
            Status = "completed",
            SubtotalAmount = 1500m,
            TotalAmount = 1500m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 10, 10, 0, 0, TimeSpan.Zero)
        };
        context.Sales.Add(saleA);

        var saleB = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantB,
            BranchId = branchB,
            SaleNumber = "VND-T-B",
            Status = "completed",
            SubtotalAmount = 90000m,
            TotalAmount = 90000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 10, 10, 0, 0, TimeSpan.Zero)
        };
        context.Sales.Add(saleB);
        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantA,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: null,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(1500m, result.Summary.GrossRevenue); // Somente Tenant A
    }

    [Fact]
    public async Task FullReconciliation_DeterministicScenario_MatchesFormulasExactly()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        // Cenário determinístico solicitado na especificação:
        // GrossRevenue = 100.000
        // Discounts = 5.000
        // Returns = 10.000
        // NetRevenue = 85.000
        // COGS = 40.000
        // GrossProfit = 45.000
        // OperatingExpenses = 20.000
        // OperatingResult = 25.000

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Produto Geral Reconciliação",
            Sku = "PROD-REC",
            Price = 100m,
            Cost = 40m
        };
        context.Products.Add(product);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "VND-REC-001",
            Status = "completed",
            SubtotalAmount = 100000m,
            DiscountAmount = 5000m,
            TotalAmount = 95000m,
            SoldAt = new DateTimeOffset(now.Year, now.Month, 15, 10, 0, 0, TimeSpan.Zero)
        };
        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            ProductId = product.Id,
            Description = "Item Venda Reconciliação",
            Quantity = 1000,
            UnitPrice = 100m,
            DiscountValue = 5000m,
            LineTotal = 95000m,
            UnitCostSnapshot = 40m,
            TotalCostSnapshot = 40000m,
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            CostStatus = "FINAL",
            CostCapturedAt = DateTimeOffset.UtcNow
        };
        sale.Items.Add(saleItem);
        context.Sales.Add(sale);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Cliente Teste Reconciliação",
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

        // Devolução: 10.000 de receita revertida
        var ret = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerId = seller.Id,
            OriginalSaleId = sale.Id,
            ReturnNumber = "DEV-REC-001",
            Status = ReturnStatus.Approved,
            TotalRefundAmount = 10000m,
            CreatedAt = new DateTimeOffset(now.Year, now.Month, 18, 11, 0, 0, TimeSpan.Zero)
        };
        context.Returns.Add(ret);

        // Conta de despesa operacional: R$ 20.000
        var despesaAccount = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Code = "3.2.01",
            NormalizedCode = "3201",
            Name = "Despesas Administrativas",
            Nature = FinancialAccountNature.OPERATING_EXPENSE,
            DreBehavior = DreBehavior.OPERATING_EXPENSE,
            Level = 3,
            IsActive = true
        };
        context.FinancialAccounts.Add(despesaAccount);

        var dateComp = new DateOnly(now.Year, now.Month, 20);
        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAG-REC-001",
            Description = "Despesa Administrativa do Mês",
            Amount = 20000m,
            OriginalAmount = 20000m,
            CompetenceDate = dateComp,
            IssueDate = dateComp,
            DueDate = dateComp,
            FinancialAccountId = despesaAccount.Id,
            Status = "OPEN"
        };
        context.FinancialPayables.Add(payable);

        await context.SaveChangesAsync();

        var service = new DreStatementService(context);
        var filter = new DreReportFilter(
            TenantId: tenantId,
            StartDate: new DateOnly(now.Year, now.Month, 1),
            EndDate: new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)),
            BranchId: branchId,
            CanViewSensitiveData: true
        );

        var result = await service.GenerateStatementAsync(filter);

        Assert.Equal(100000m, result.Summary.GrossRevenue);
        Assert.Equal(5000m, result.Sections.First(s => s.Code == "SEC_DEDUCTIONS").Lines.First(l => l.Code == "2.1").Value * -1);
        Assert.Equal(10000m, result.Sections.First(s => s.Code == "SEC_DEDUCTIONS").Lines.First(l => l.Code == "2.2").Value * -1);
        Assert.Equal(85000m, result.Summary.NetRevenue);
        Assert.Equal(40000m, result.Summary.Cogs);
        Assert.Equal(45000m, result.Summary.GrossProfit);
        Assert.Equal(20000m, result.Summary.OperatingExpenses);
        Assert.Equal(25000m, result.Summary.OperatingResult);

        // Verificação exata da fórmula de reconciliação:
        Assert.Equal(result.Summary.NetRevenue, result.Summary.GrossRevenue - 5000m - 10000m);
        Assert.Equal(result.Summary.GrossProfit, result.Summary.NetRevenue - result.Summary.Cogs);
        Assert.Equal(result.Summary.OperatingResult, result.Summary.GrossProfit - result.Summary.OperatingExpenses);
    }
}
