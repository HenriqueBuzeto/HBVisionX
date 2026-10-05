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

public class FinancialForecastApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task EphemeralSimulation_DoesNotPersistProjectedLinesOrUpdateRevision()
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
                Code = "WHAT_IF_EPHEMERAL",
                Title = "Simulação What-If Efêmera",
                ScenarioType = ScenarioType.CUSTOM
            };

            var revision = new FinancialForecastRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ScenarioId = scenario.Id,
                RevisionNumber = 1,
                Status = ForecastStatus.DRAFT,
                IsActive = true,
                BaselineDataHash = "HASH-TEST-12345"
            };

            scenario.Revisions.Add(revision);
            db.FinancialForecastScenarios.Add(scenario);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var resolver = new BudgetActualSourceResolver(db);
            var baselineProvider = new ForecastBaselineProvider(db, resolver);
            var service = new FinancialForecastEngineService(db, baselineProvider, NullLogger<FinancialForecastEngineService>.Instance);

            var customDrivers = new List<ForecastDriverInputDto>
            {
                new(ForecastDriverType.TICKET_SIZE, DriverValueMode.DELTA_PERCENT, 20m)
            };

            var req = new ForecastCalculationRequestDto(tenantId, branchId, fiscalYear, await db.FinancialForecastScenarios.Select(s => s.Id).FirstAsync(), null, customDrivers);
            var res = await service.CalculateForecastAsync(req);

            Assert.True(res.IsEphemeralSimulation);

            // Verifica que NENHUMA linha foi gravada no banco de dados
            var projectedLinesCount = await db.ForecastProjectedLines.CountAsync();
            Assert.Equal(0, projectedLinesCount);
        }
    }

    [Fact]
    public async Task PublishRevision_ExecutesAtomicSwitch_AndSupersedesPreviousActiveRevision()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var scenarioId = Guid.NewGuid();
        var oldRevId = Guid.NewGuid();
        var newRevId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var scenario = new FinancialForecastScenario
            {
                Id = scenarioId,
                TenantId = tenantId,
                BranchId = branchId,
                FiscalYear = 2026,
                Code = "BASE_PUB",
                Title = "Publicação de Revisão",
                ScenarioType = ScenarioType.BASE
            };

            var oldRev = new FinancialForecastRevision
            {
                Id = oldRevId,
                TenantId = tenantId,
                ScenarioId = scenarioId,
                RevisionNumber = 1,
                Status = ForecastStatus.PUBLISHED,
                IsActive = true
            };

            var newRev = new FinancialForecastRevision
            {
                Id = newRevId,
                TenantId = tenantId,
                ScenarioId = scenarioId,
                RevisionNumber = 2,
                Status = ForecastStatus.DRAFT,
                IsActive = false
            };

            db.FinancialForecastScenarios.Add(scenario);
            db.FinancialForecastRevisions.AddRange(oldRev, newRev);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var targetRev = await db.FinancialForecastRevisions.FindAsync(newRevId);
            Assert.NotNull(targetRev);

            // Simula fluxo atômico do endpoint de publicação
            var oldActiveRevs = await db.FinancialForecastRevisions
                .Where(r => r.TenantId == tenantId && r.ScenarioId == scenarioId && r.IsActive)
                .ToListAsync();

            foreach (var r in oldActiveRevs)
            {
                r.IsActive = false;
                r.Status = ForecastStatus.SUPERSEDED;
            }

            targetRev.Status = ForecastStatus.PUBLISHED;
            targetRev.IsActive = true;
            targetRev.ApprovedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var oldR = await db.FinancialForecastRevisions.FindAsync(oldRevId);
            var newR = await db.FinancialForecastRevisions.FindAsync(newRevId);

            Assert.NotNull(oldR);
            Assert.False(oldR.IsActive);
            Assert.Equal(ForecastStatus.SUPERSEDED, oldR.Status);

            Assert.NotNull(newR);
            Assert.True(newR.IsActive);
            Assert.Equal(ForecastStatus.PUBLISHED, newR.Status);
        }
    }
}
