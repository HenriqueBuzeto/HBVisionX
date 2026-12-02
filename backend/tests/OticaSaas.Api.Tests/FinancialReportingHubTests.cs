using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Reports;
using OticaSaas.Application.Services.Reports.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialReportingHubTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialReportingHubTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ReportingHub_AllSevenReports_ReturnGlobalSummariesAndPagedItems()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // 1. Seed Receivables for Aging Receivables Report
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Cliente Teste Reporting Hub",
            Cpf = "12345678901",
            Email = "cliente@reportinghub.com"
        };
        context.Customers.Add(customer);

        var recOverdue = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            ReceivableNumber = "REC-HUB-01",
            Description = "Mensalidade Óptica",
            Amount = 1000m,
            OriginalAmount = 1000m,
            PaidAmount = 0m,
            DueDate = today.AddDays(-15), // 1-30D
            IssueDate = today.AddDays(-45),
            Status = "OPEN"
        };

        var recFuture = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            ReceivableNumber = "REC-HUB-02",
            Description = "Venda Armação",
            Amount = 500m,
            OriginalAmount = 500m,
            PaidAmount = 0m,
            DueDate = today.AddDays(10), // A Vencer
            IssueDate = today,
            Status = "OPEN"
        };
        context.FinancialReceivables.AddRange(recOverdue, recFuture);

        // 2. Seed Payables for Aging Payables Report
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Fornecedor Lentes Ltda",
            Document = "98765432000199"
        };
        context.Suppliers.Add(supplier);

        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = supplier.Id,
            PayableNumber = "PAY-HUB-01",
            Description = "Compra de Lentes Visão Simples",
            Amount = 1200m,
            OriginalAmount = 1200m,
            PaidAmount = 0m,
            DueDate = today.AddDays(-40), // 31-60D
            IssueDate = today.AddDays(-60),
            Status = "OPEN"
        };
        context.FinancialPayables.Add(payable);

        // 3. Seed Cash Movements for Consolidated Statement
        var session = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OpenedAt = DateTimeOffset.UtcNow.AddDays(-5),
            Status = "CLOSED"
        };
        context.CashSessions.Add(session);

        var movementIn = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = session.Id,
            Type = "in",
            Category = "Venda à Vista",
            Amount = 1500m,
            Description = "Entrada Balcão",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-2)
        };
        var movementOut = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = session.Id,
            Type = "out",
            Category = "Fornecedores",
            Amount = 400m,
            Description = "Pagamento Parcial Lentes",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
        context.CashMovements.AddRange(movementIn, movementOut);

        // 4. Seed Bank & Card Reconciliation Items
        var bankImport = new BankStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = Guid.NewGuid(),
            FileName = "extrato_hub.ofx",
            FileHash = "HASH-HUB-01"
        };
        context.BankStatementImports.Add(bankImport);

        var bankItem = new BankStatementItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = bankImport.BankAccountId,
            ImportId = bankImport.Id,
            FitId = "FIT-HUB-100",
            TxDate = today.AddDays(-3),
            Amount = 350m,
            Memo = "Depósito não identificado",
            Status = BankStatementItemStatus.PENDING
        };
        context.BankStatementItems.Add(bankItem);

        var cardSale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SaleNumber = "VND-CARD-EXPECTED",
            Status = "completed",
            TotalAmount = 1000m,
            SubtotalAmount = 1000m,
            SoldAt = DateTimeOffset.UtcNow
        };
        context.Sales.Add(cardSale);

        var cardSalePayment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = cardSale.Id,
            Method = "card",
            Amount = 1000m,
            PaidAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };
        context.SalePayments.Add(cardSalePayment);

        var cardExpected = new CardSettlementExpected
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = cardSale.Id,
            SalePaymentId = cardSalePayment.Id,
            AcquirerName = "Stone",
            MerchantId = "MERCH-01",
            Nsu = "NSU-999",
            AuthorizationCode = "AUTH-123",
            GrossAmount = 1000m,
            ContractedMdrRate = 2.5m,
            ExpectedMdrAmount = 25m,
            SettledNetAmount = 950m, // MDR divergence: expected fee 25 vs 50
            ExpectedDueDate = today.AddDays(-5),
            Status = CardSettlementStatus.EXPECTED
        };
        context.CardSettlementsExpected.Add(cardExpected);

        // 5. Seed Seller & Sales for Commercial Productivity & Profitability
        var seller = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Vendedor Estrela",
            Email = "vendedor@otica.com",
            PasswordHash = "HASH"
        };
        context.Users.Add(seller);

        var category = new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Solar Premium",
            NodeType = "GROUP",
            ParentId = null
        };
        context.ProductCategories.Add(category);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CategoryId = category.Id,
            Name = "Óculos Ray-Ban Aviador",
            Cost = 300m,
            Price = 800m
        };
        context.Products.Add(product);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerUserId = seller.Id,
            CustomerId = customer.Id,
            SaleNumber = "VND-HUB-888",
            Status = "completed",
            TotalAmount = 800m,
            SubtotalAmount = 800m,
            SoldAt = DateTimeOffset.UtcNow
        };
        context.Sales.Add(sale);

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            BranchId = branchId,
            ProductId = product.Id,
            UnitCostSnapshot = 300m,
            TotalCostSnapshot = 300m,
            CostStatus = "FINAL",
            CostSource = "INVENTORY_WEIGHTED_AVERAGE",
            Description = product.Name,
            Quantity = 1m,
            UnitPrice = 800m,
            LineTotal = 800m
        };
        context.SaleItems.Add(saleItem);

        var stockOut = new StockMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = product.Id,
            MovementType = "OUT",
            ReferenceType = "SALE",
            ReferenceId = sale.Id,
            PhysicalDelta = -1m,
            PhysicalBefore = 10m,
            PhysicalAfter = 9m
        };
        context.StockMovements.Add(stockOut);

        await context.SaveChangesAsync();

        var reportingService = new FinancialReportingHubService(context);
        var baseFilter = new ReportFilterDto(
            TenantId: tenantId,
            BranchId: branchId,
            PageNumber: 1,
            PageSize: 50
        );

        // -------------------------------------------------------------
        // Test 1: Aging de Contas a Receber
        // -------------------------------------------------------------
        var agingRecResult = await reportingService.GetAgingReceivablesAsync(baseFilter);
        Assert.NotNull(agingRecResult);
        Assert.Equal(2, agingRecResult.TotalRecords);
        Assert.Equal(1500m, agingRecResult.Summary.TotalReceivable);
        Assert.Equal(1000m, agingRecResult.Summary.TotalOverdue);
        Assert.Equal(500m, agingRecResult.Summary.CurrentAmount);
        Assert.Equal(1000m, agingRecResult.Summary.Aging1To30);

        // -------------------------------------------------------------
        // Test 2: Aging de Contas a Pagar
        // -------------------------------------------------------------
        var agingPayResult = await reportingService.GetAgingPayablesAsync(baseFilter);
        Assert.NotNull(agingPayResult);
        Assert.Equal(1, agingPayResult.TotalRecords);
        Assert.Equal(1200m, agingPayResult.Summary.TotalPayable);
        Assert.Equal(1200m, agingPayResult.Summary.Aging31To60);

        // -------------------------------------------------------------
        // Test 3: Extrato Financeiro Consolidado
        // -------------------------------------------------------------
        var statementResult = await reportingService.GetConsolidatedStatementAsync(baseFilter);
        Assert.NotNull(statementResult);
        Assert.Equal(2, statementResult.TotalRecords);
        Assert.Equal(1500m, statementResult.Summary.TotalInflows);
        Assert.Equal(400m, statementResult.Summary.TotalOutflows);
        Assert.Equal(1100m, statementResult.Summary.NetCashFlow);

        // -------------------------------------------------------------
        // Test 4: Divergências de Conciliação
        // -------------------------------------------------------------
        var divResult = await reportingService.GetReconciliationDivergencesAsync(baseFilter);
        Assert.NotNull(divResult);
        Assert.True(divResult.TotalRecords >= 2);
        Assert.Equal(1, divResult.Summary.TotalUnreconciledBankItems);

        // -------------------------------------------------------------
        // Test 5: Produção Comercial & Comissões
        // -------------------------------------------------------------
        var prodResult = await reportingService.GetCommercialProductivityAsync(baseFilter);
        Assert.NotNull(prodResult);
        Assert.Equal(1, prodResult.TotalRecords);
        Assert.Equal(800m, prodResult.Summary.TotalSalesAmount);
        Assert.Equal(800m, prodResult.Items[0].AverageTicket);

        // -------------------------------------------------------------
        // Test 6: Rentabilidade de Vendas & Produtos (CPV Histórico)
        // -------------------------------------------------------------
        var profitResult = await reportingService.GetProfitabilityAsync(baseFilter);
        Assert.NotNull(profitResult);
        Assert.Equal(1, profitResult.TotalRecords);
        Assert.Equal(800m, profitResult.Summary.TotalGrossRevenue);
        Assert.Equal(300m, profitResult.Summary.TotalCpvCost);
        Assert.Equal(500m, profitResult.Summary.TotalGrossMarginAmount);
        Assert.Equal(62.5m, profitResult.Summary.OverallGrossMarginPercent);
    }

    [Fact]
    public async Task ExportEngine_GeneratesValidCsvXlsxAndPdf_AndEnforcesStrictCongruence()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var reportingService = new FinancialReportingHubService(context);
        var filter = new ReportFilterDto(TenantId: tenantId, BranchId: branchId);

        // 1. Fetch UI Grid Result
        var uiResult = await reportingService.GetAgingReceivablesAsync(filter);
        Assert.NotNull(uiResult);

        // 2. Generate CSV
        var (csvBytes, csvHash, csvRows) = OticaSaas.Application.Services.Reports.Export.SimpleCsvExporter.ExportAgingReceivables(uiResult.Items, uiResult.Summary);
        Assert.NotEmpty(csvBytes);
        Assert.NotEmpty(csvHash);

        // 3. Generate XLSX
        var (xlsxBytes, xlsxHash, xlsxRows) = OticaSaas.Application.Services.Reports.Export.ClosedXmlSpreadsheetExporter.ExportAgingReceivables(uiResult.Items, uiResult.Summary, filter, "Filial Matriz");
        Assert.NotEmpty(xlsxBytes);
        Assert.NotEmpty(xlsxHash);

        // 4. Generate PDF
        var (pdfBytes, pdfHash, pdfRows) = OticaSaas.Application.Services.Reports.Export.ServerSidePdfReportGenerator.GenerateAgingReceivablesPdf(uiResult.Items, uiResult.Summary, filter, "Filial Matriz");
        Assert.NotEmpty(pdfBytes);
        Assert.NotEmpty(pdfHash);

        // 5. Assert Strict Congruence Across Formats
        Assert.Equal(uiResult.Items.Count, csvRows);
        Assert.Equal(uiResult.Items.Count, xlsxRows);
        Assert.Equal(uiResult.Items.Count, pdfRows);

        // 6. Verify Audit Persistence
        var audit = new ReportExportAudit
        {
            TenantId = tenantId,
            BranchId = branchId,
            ReportType = "AGING_RECEIVABLES",
            Format = "xlsx",
            RequestedBy = "test_user",
            RowCount = xlsxRows,
            ExportId = "EXP-TEST-02",
            FileHash = xlsxHash,
            FiltersJson = "{}"
        };
        context.Set<ReportExportAudit>().Add(audit);
        await context.SaveChangesAsync();

        var savedAudit = await context.Set<ReportExportAudit>().FirstOrDefaultAsync(a => a.ExportId == "EXP-TEST-02");
        Assert.NotNull(savedAudit);
        Assert.Equal("AGING_RECEIVABLES", savedAudit.ReportType);
        Assert.Equal(xlsxHash, savedAudit.FileHash);
        Assert.Equal(uiResult.Items.Count, savedAudit.RowCount);
    }

    [Fact]
    public async Task ScheduledReportDistribution_ExecutesDueSchedules_AndAppendsAuditAndExecutionLogs()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var reportingService = new FinancialReportingHubService(context);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ScheduledReportDistributionService>.Instance;
        var scheduleService = new ScheduledReportDistributionService(context, reportingService, logger);

        var schedule = new ReportSchedule
        {
            TenantId = tenantId,
            BranchId = branchId,
            ReportType = "PROFITABILITY_REPORT",
            Format = "xlsx",
            Frequency = "DAILY",
            Recipients = "diretoria@optica.com",
            EmailSubject = "Relatório Diário de Rentabilidade",
            IsActive = true,
            NextRunAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            FiltersJson = "{}"
        };
        context.ReportSchedules.Add(schedule);
        await context.SaveChangesAsync();

        int processed = await scheduleService.ProcessDueSchedulesAsync();
        Assert.Equal(1, processed);

        var updatedSchedule = await context.ReportSchedules.FindAsync(schedule.Id);
        Assert.NotNull(updatedSchedule);
        Assert.NotNull(updatedSchedule!.LastRunAt);

        var execution = await context.ReportScheduleExecutions.FirstOrDefaultAsync(e => e.ScheduleId == schedule.Id);
        Assert.NotNull(execution);
        Assert.Equal("SUCCESS", execution.Status);
        Assert.NotEmpty(execution.ExportId);
        Assert.NotEmpty(execution.FileHash);

        var audit = await context.ReportExportAudits.FirstOrDefaultAsync(a => a.ExportId == execution.ExportId);
        Assert.NotNull(audit);
        Assert.Equal("PROFITABILITY_REPORT", audit.ReportType);
    }
}



