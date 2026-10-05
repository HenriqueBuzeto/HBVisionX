using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Application.Services.Forecast;
using OticaSaas.Application.Services.Forecast.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialForecastEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task Ticket10Percent_And_Volume10Percent_Yields21PercentRevenueIncrease()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var scenario = new FinancialForecastScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Code = "TEST_WHAT_IF",
                Title = "Test Scenario",
                ScenarioType = ScenarioType.CUSTOM
            };

            db.FinancialForecastScenarios.Add(scenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var scenario = await db.FinancialForecastScenarios.FirstAsync();
            var resolver = new BudgetActualSourceResolver(db);
            var baselineProvider = new ForecastBaselineProvider(db, resolver);
            var service = new FinancialForecastEngineService(db, baselineProvider, NullLogger<FinancialForecastEngineService>.Instance);

            // Drivers: Ticket +10% e Volume +10%
            var customDrivers = new List<ForecastDriverInputDto>
            {
                new(ForecastDriverType.TICKET_SIZE, DriverValueMode.DELTA_PERCENT, 10m),
                new(ForecastDriverType.SALES_VOLUME, DriverValueMode.DELTA_PERCENT, 10m)
            };

            var req = new ForecastCalculationRequestDto(tenantId, branchId, fiscalYear, scenario.Id, null, customDrivers);
            var res = await service.CalculateForecastAsync(req);

            Assert.True(res.IsEphemeralSimulation);
            // 1.10 * 1.10 = 1.21 (Receita mensal base de 10.000 vira 12.100 por mês => Total no ano = 145.200)
            var januaryLine = res.MonthlyLines.First(l => l.Month == 1);
            Assert.Equal(12100.00m, januaryLine.ProjectedAccruedGrossRevenue);
        }
    }

    [Fact]
    public async Task DelinquencyIncrease_ReducesCashInflow_WithoutAffectingAccruedRevenue()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var scenario = new FinancialForecastScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Code = "STRESS_DELINQUENCY",
                Title = "Estresse de Inadimplência",
                ScenarioType = ScenarioType.CONSERVATIVE
            };

            db.FinancialForecastScenarios.Add(scenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var scenario = await db.FinancialForecastScenarios.FirstAsync();
            var resolver = new BudgetActualSourceResolver(db);
            var baselineProvider = new ForecastBaselineProvider(db, resolver);
            var service = new FinancialForecastEngineService(db, baselineProvider, NullLogger<FinancialForecastEngineService>.Instance);

            // Driver: Inadimplência de 15%
            var customDrivers = new List<ForecastDriverInputDto>
            {
                new(ForecastDriverType.DELINQUENCY_RATE, DriverValueMode.DELTA_PERCENT, 15m)
            };

            var req = new ForecastCalculationRequestDto(tenantId, branchId, fiscalYear, scenario.Id, null, customDrivers);
            var res = await service.CalculateForecastAsync(req);

            var jan = res.MonthlyLines.First(l => l.Month == 1);
            // DRE Econômica permanece inalterada (10.000 por mês)
            Assert.Equal(10000.00m, jan.ProjectedAccruedGrossRevenue);
            // Caixa Inflow sofre redução de 15% (10.000 * 0.85 = 8.500)
            Assert.Equal(8500.00m, jan.ProjectedCashInflow);
        }
    }

    [Fact]
    public async Task InvalidDriverCombination_ThrowsInvalidDriverCombinationException()
    {
        // Ticket size com DELTA_DAYS é incompatível e deve lançar exceção
        Assert.Throws<InvalidDriverCombinationException>(() =>
        {
            ForecastDriverValidator.Validate(ForecastDriverType.TICKET_SIZE, DriverValueMode.DELTA_DAYS);
        });
    }

    [Fact]
    public async Task NegativeCashBalance_GeneratesCashShortfall()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        int fiscalYear = 2026;

        using (var db = CreateDbContext(dbName))
        {
            var scenario = new FinancialForecastScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = fiscalYear,
                Code = "EXPENSE_STRESS",
                Title = "Estresse de Despesas",
                ScenarioType = ScenarioType.CONSERVATIVE
            };

            db.FinancialForecastScenarios.Add(scenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var scenario = await db.FinancialForecastScenarios.FirstAsync();
            var resolver = new BudgetActualSourceResolver(db);
            var baselineProvider = new ForecastBaselineProvider(db, resolver);
            var service = new FinancialForecastEngineService(db, baselineProvider, NullLogger<FinancialForecastEngineService>.Instance);

            // Crescimento de Despesas de +100% (Despesa vira 12.000 vs Caixa Inflow 10.000 => Net Cash = -2.000, Shortfall = 2.000)
            var customDrivers = new List<ForecastDriverInputDto>
            {
                new(ForecastDriverType.EXPENSE_GROWTH, DriverValueMode.DELTA_PERCENT, 100m)
            };

            var req = new ForecastCalculationRequestDto(tenantId, branchId, fiscalYear, scenario.Id, null, customDrivers);
            var res = await service.CalculateForecastAsync(req);

            var jan = res.MonthlyLines.First(l => l.Month == 1);
            Assert.Equal(-2000.00m, jan.ProjectedNetCashBalance);
            Assert.Equal(2000.00m, jan.ProjectedCashShortfall);

            // Validação de SHA-256 completo de 64 caracteres
            Assert.NotNull(res.BaselineDataHash);
            Assert.Equal(64, res.BaselineDataHash.Length);
        }
    }
}
