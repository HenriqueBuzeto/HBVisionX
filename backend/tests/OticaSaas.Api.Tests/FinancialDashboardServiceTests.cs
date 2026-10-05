using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialDashboardServiceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialDashboardServiceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetExecutiveSummary_CalculatesCoherentKPIs_WithBaseZeroHandlingAndDrillDown()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var cashFlowService = new CashFlowConsolidatedService(context);
        var dashboardService = new ExecutiveFinancialDashboardService(context, cashFlowService);

        // Seed Sales
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "V-DASH-01",
            Status = "completed",
            TotalAmount = 1500m,
            SubtotalAmount = 1500m,
            SoldAt = DateTimeOffset.UtcNow
        };
        context.Sales.Add(sale);

        // Seed Overdue Receivable & Payable
        var overdueRec = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReceivableNumber = "REC-DASH-01",
            Amount = 800m,
            OriginalAmount = 800m,
            PaidAmount = 0m,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10)),
            Status = "OPEN"
        };
        context.FinancialReceivables.Add(overdueRec);

        var overduePay = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            PayableNumber = "PAY-DASH-01",
            Amount = 400m,
            OriginalAmount = 400m,
            PaidAmount = 0m,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
            Status = "OPEN"
        };
        context.FinancialPayables.Add(overduePay);

        await context.SaveChangesAsync();

        var filter = new FinancialDashboardFilter(tenantId, branchId, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)), DateOnly.FromDateTime(DateTime.UtcNow));
        var summary = await dashboardService.GetExecutiveSummaryAsync(filter);

        Assert.NotNull(summary);
        Assert.Equal(1500m, summary.GrossRevenue.CurrentValue);
        Assert.Equal(1500m, summary.AverageTicket.CurrentValue);
        Assert.Equal(800m, summary.OverdueReceivables.CurrentValue);
        Assert.Equal(400m, summary.OverduePayables.CurrentValue);

        // Validação da base zero para comparação
        Assert.False(summary.GrossRevenue.ComparisonAvailable);
        Assert.Null(summary.GrossRevenue.VariationPercent);

        // Validação de URLs de drill-down
        Assert.Equal("/financeiro/receber?status=OVERDUE", summary.OverdueReceivables.DrillDownUrl);
        Assert.Equal("/financeiro/pagar?status=OVERDUE", summary.OverduePayables.DrillDownUrl);
    }
}
