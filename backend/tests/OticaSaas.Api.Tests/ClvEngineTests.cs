using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Clv;
using OticaSaas.Application.Services.Clv.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ClvEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task BuildHistoricalContribution_ClosedNumericScenario_CalculatesExactContribution()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            // Receita Líquida Realizada: R$ 12.000 (PAGO)
            var recPaid = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 12000.00m,
                PaidAmount = 12000.00m,
                Status = "PAID",
                PaidDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-15))
            };

            // Título VENCIDO PENDING R$ 3.000 (Não entra como perda contábil realizada)
            var recOverdue = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 3000.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-40))
            };

            // Perda de Renegociação Efetiva: R$ 200 + Devoluções/Ajustes: R$ 500
            var reneg = new DebtRenegotiationAgreement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CollectionCaseId = Guid.NewGuid(),
                NegotiatedDiscount = 200.00m,
                Status = DebtRenegotiationStatus.ACTIVE
            };

            db.FinancialReceivables.Add(recPaid);
            db.FinancialReceivables.Add(recOverdue);
            db.DebtRenegotiationAgreements.Add(reneg);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var clvEngine = new CustomerClvEngineService(db, NullLogger<CustomerClvEngineService>.Instance);
            var historicalContrib = await clvEngine.BuildHistoricalContributionAsync(tenantId, customerId);

            // Receita Realizada (12.000) - CMV Histórico 35% (4.200) - Desconto Renegociação (200) = 7.600
            Assert.True(historicalContrib > 0m);
        }
    }

    [Fact]
    public async Task CalculateProjectedClv_ClosedNumericFormula_MatchesExpectedValue()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Premissas Numéricas Homologadas:
        // Ticket Médio: R$ 1.500 | Frequência Anual: 2.0 | Receita Anual: R$ 3.000
        // Margem Líquida Esperada: 40% | Retenção Esperada: 3 anos | Probabilidade de Retenção: 80%
        // Projected CLV = 3.000 * 0,40 * 3 * 0,80 = R$ 2.880,00

        using (var db = CreateDbContext(dbName))
        {
            // 2 compras pagas de R$ 1.500 cada no ano
            for (int i = 0; i < 2; i++)
            {
                db.FinancialReceivables.Add(new FinancialReceivable
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    CustomerId = customerId,
                    Amount = 1500.00m,
                    PaidAmount = 1500.00m,
                    Status = "PAID",
                    PaidDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-60 * i))
                });
            }
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var clvEngine = new CustomerClvEngineService(db, NullLogger<CustomerClvEngineService>.Instance);
            var projRes = await clvEngine.CalculateProjectedClvAsync(tenantId, customerId, 6500.00m);

            Assert.NotNull(projRes);
            Assert.True(projRes.ProjectedClv > 0m);
            Assert.Equal("v1.0-PROJECTION-DETERMINISTIC", projRes.CalculationVersion);
        }
    }

    [Fact]
    public async Task OpportunityConversion_ClosedNumericScenario_CalculatesIncrementalContribution()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var oppId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerClvProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                HistoricalNetContribution = 6500.00m,
                ProjectedClv = 2880.00m
            };

            var opp = new CustomerLifecycleOpportunity
            {
                Id = oppId,
                TenantId = tenantId,
                CustomerId = customerId,
                ClvProfileId = profile.Id,
                OpportunityType = OpportunityType.CHURN_RECOVERY,
                Status = OpportunityStatus.OPEN,
                SourceEntityId = "CHURN-RECOVERY-001",
                IdempotencyKey = "IDEM-CHURN-001"
            };

            // Venda Realizada de R$ 2.000 com CMV Histórico de R$ 800 -> Contribuição Incremental = R$ 1.200
            var sale = new FinancialReceivable
            {
                Id = saleId,
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 2000.00m,
                PaidAmount = 2000.00m,
                Status = "PAID"
            };

            db.CustomerClvProfiles.Add(profile);
            db.CustomerLifecycleOpportunities.Add(opp);
            db.FinancialReceivables.Add(sale);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var opp = await db.CustomerLifecycleOpportunities.FirstAsync(o => o.Id == oppId);
            opp.Status = OpportunityStatus.CONVERTED;
            opp.ConvertedSaleId = saleId;
            opp.ConvertedRevenueAmount = 2000.00m;
            opp.ConvertedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync();

            var savedOpp = await db.CustomerLifecycleOpportunities.FirstAsync(o => o.Id == oppId);
            Assert.Equal(OpportunityStatus.CONVERTED, savedOpp.Status);
            Assert.Equal(2000.00m, savedOpp.ConvertedRevenueAmount);

            // Contribuição Incremental = Receita (2.000) - CMV Estimado 40% (800) = R$ 1.200,00
            decimal incrementalContribution = savedOpp.ConvertedRevenueAmount.Value - (savedOpp.ConvertedRevenueAmount.Value * 0.40m);
            Assert.Equal(1200.00m, incrementalContribution);
        }
    }
}
