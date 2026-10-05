using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialForecastDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CanPersistForecastScenario_WithRevisions_Drivers_AndProjectedLines()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var scenario = new FinancialForecastScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = 2026,
                Code = "BASE_2026",
                Title = "Cenário Base 2026",
                ScenarioType = ScenarioType.BASE,
                HorizonMode = ForecastHorizonMode.FISCAL_YEAR,
                HorizonStart = new DateOnly(2026, 1, 1),
                HorizonEnd = new DateOnly(2026, 12, 31)
            };

            var rev1 = new FinancialForecastRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ScenarioId = scenario.Id,
                RevisionNumber = 1,
                Title = "Versão Inicial Rascunho",
                Status = ForecastStatus.DRAFT,
                IsActive = false,
                BaselineCutoffAt = DateTimeOffset.UtcNow,
                BaselineDataHash = "HASH-BASE-V1-12345"
            };

            var rev2 = new FinancialForecastRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ScenarioId = scenario.Id,
                RevisionNumber = 2,
                Title = "Versão Publicada Oficial",
                Status = ForecastStatus.PUBLISHED,
                IsActive = true,
                BaselineCutoffAt = DateTimeOffset.UtcNow,
                BaselineDataHash = "HASH-BASE-V2-67890"
            };

            var driverTicket = new ForecastDriverParameter
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev2.Id,
                DriverType = ForecastDriverType.TICKET_SIZE,
                ValueMode = DriverValueMode.DELTA_PERCENT,
                NumericValue = 5.5m, // +5.5% no Ticket Médio
                Description = "Aumento projetado no Ticket Médio"
            };

            var projectedLine = new ForecastProjectedLine
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RevisionId = rev2.Id,
                Month = 1,
                ProjectedAccruedGrossRevenue = 150000.00m,
                ProjectedAccruedOperatingExpenses = 80000.00m,
                ProjectedAccruedNetProfit = 70000.00m,
                ProjectedCashInflow = 140000.00m,
                ProjectedCashOutflow = 75000.00m,
                ProjectedNetCashBalance = 65000.00m,
                ProjectedCashShortfall = 0m
            };

            rev2.Drivers.Add(driverTicket);
            rev2.ProjectedLines.Add(projectedLine);
            scenario.Revisions.Add(rev1);
            scenario.Revisions.Add(rev2);

            db.FinancialForecastScenarios.Add(scenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedScenario = await db.FinancialForecastScenarios
                .Include(s => s.Revisions)
                .ThenInclude(r => r.Drivers)
                .Include(s => s.Revisions)
                .ThenInclude(r => r.ProjectedLines)
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Code == "BASE_2026");

            Assert.NotNull(savedScenario);
            Assert.Equal(2, savedScenario.Revisions.Count);

            var activeRev = savedScenario.Revisions.FirstOrDefault(r => r.IsActive);
            Assert.NotNull(activeRev);
            Assert.Equal(2, activeRev.RevisionNumber);
            Assert.Equal("HASH-BASE-V2-67890", activeRev.BaselineDataHash);
            Assert.Single(activeRev.Drivers);
            Assert.Equal(DriverValueMode.DELTA_PERCENT, activeRev.Drivers.First().ValueMode);
            Assert.Equal(5.5m, activeRev.Drivers.First().NumericValue);
            Assert.Single(activeRev.ProjectedLines);
            Assert.Equal(150000.00m, activeRev.ProjectedLines.First().ProjectedAccruedGrossRevenue);
        }
    }

    [Fact]
    public async Task CorporateScenario_PreservesNullBranchIdSemantics()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var corpScenario = new FinancialForecastScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = null, // Corporativo Consolidado
                FiscalYear = 2026,
                Code = "CORP_CONSERVATIVE_2026",
                Title = "Cenário Corporativo Conservador",
                ScenarioType = ScenarioType.CONSERVATIVE,
                HorizonMode = ForecastHorizonMode.FISCAL_YEAR
            };

            db.FinancialForecastScenarios.Add(corpScenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.FinancialForecastScenarios
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Code == "CORP_CONSERVATIVE_2026");

            Assert.NotNull(saved);
            Assert.Null(saved.BranchId);
            Assert.Equal(ScenarioType.CONSERVATIVE, saved.ScenarioType);
        }
    }
}
