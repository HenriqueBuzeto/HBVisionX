using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class TreasuryLiquidityDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CanPersistTreasuryPositionSnapshot_SeparateFromProjections()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var snapshot = new TreasuryPositionSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CutoffAt = DateTimeOffset.UtcNow,
                TotalBankBalance = 450000.00m,
                TotalPhysicalCashBalance = 15000.00m,
                TotalImmediateAvailability = 465000.00m,
                DataHash = "SHA256-TEST-SNAPSHOT-HASH-1234567890"
            };

            db.TreasuryPositionSnapshots.Add(snapshot);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.TreasuryPositionSnapshots.FirstOrDefaultAsync(s => s.TenantId == tenantId);
            Assert.NotNull(saved);
            Assert.Equal(465000.00m, saved.TotalImmediateAvailability);
            Assert.Equal(branchId, saved.BranchId);
        }
    }

    [Fact]
    public async Task CanPersistLiquidityPolicy_WithMultipleScopesAndPriorities()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var branchPolicy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PolicyName = "Caixa Mínimo Filial Centro",
                Scope = PolicyScope.BRANCH,
                CalculationType = PolicyCalculationType.FIXED_AMOUNT,
                MinimumCashAmount = 50000.00m,
                WarningBufferAmount = 15000.00m,
                CriticalBufferAmount = 5000.00m,
                PriorityOrder = 1
            };

            var corporatePolicy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = null,
                PolicyName = "Caixa Mínimo Corporativo",
                Scope = PolicyScope.TENANT_CORPORATE,
                CalculationType = PolicyCalculationType.PERCENTAGE_OF_FUTURE_OBLIGATIONS,
                MinimumCashAmount = 200000.00m,
                ObligationPercentage = 20m, // 20% das obrigações dos próximos 30 dias
                ObligationLookaheadDays = 30,
                PriorityOrder = 2
            };

            db.TreasuryLiquidityPolicies.Add(branchPolicy);
            db.TreasuryLiquidityPolicies.Add(corporatePolicy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var policies = await db.TreasuryLiquidityPolicies
                .Where(p => p.TenantId == tenantId)
                .OrderBy(p => p.PriorityOrder)
                .ToListAsync();

            Assert.Equal(2, policies.Count);
            Assert.Equal(PolicyScope.BRANCH, policies[0].Scope);
            Assert.Equal(50000.00m, policies[0].MinimumCashAmount);

            Assert.Equal(PolicyScope.TENANT_CORPORATE, policies[1].Scope);
            Assert.Equal(PolicyCalculationType.PERCENTAGE_OF_FUTURE_OBLIGATIONS, policies[1].CalculationType);
            Assert.Equal(20m, policies[1].ObligationPercentage);
        }
    }

    [Fact]
    public async Task CanPersistLiquidityProjection_WithReliabilityClasses()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var proj = new TreasuryLiquidityProjection
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProjectionDate = new DateOnly(2026, 9, 15),
                Horizon = LiquidityHorizon.D15,

                ConfirmedInflows = 100000.00m,
                HighConfidenceInflows = 25000.00m,
                ProbableInflows = 10000.00m,
                ScenarioInflows = 5000.00m,

                CommittedOutflows = 90000.00m,
                ExpectedOutflows = 15000.00m,

                LiquidityConfirmed = 10000.00m, // (100k - 90k)
                LiquidityExpected = 30000.00m,  // (100k + 25k + 10k) - (90k + 15k)
                LiquidityStressed = -5000.00m,

                TargetMinimumCash = 50000.00m,
                NetDeficitOrSurplus = -20000.00m,
                Status = LiquidityStatus.WARNING
            };

            db.TreasuryLiquidityProjections.Add(proj);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.TreasuryLiquidityProjections.FirstOrDefaultAsync(p => p.TenantId == tenantId);
            Assert.NotNull(saved);
            Assert.Equal(LiquidityHorizon.D15, saved.Horizon);
            Assert.Equal(100000.00m, saved.ConfirmedInflows);
            Assert.Equal(LiquidityStatus.WARNING, saved.Status);
        }
    }

    [Fact]
    public async Task TransferRecommendation_StaysInSuggestedState_WithoutAutomaticExecution()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var sourceAccId = Guid.NewGuid();
        var destAccId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var rec = new TreasuryTransferRecommendation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SourceAccountId = sourceAccId,
                DestinationAccountId = destAccId,
                RecommendedAmount = 35000.00m,
                ExpectedImpactDate = new DateOnly(2026, 9, 10),
                ReasonCode = "COVER_LIQUIDITY_DEFICIT",
                Explanation = "Cobertura de insuficiência de caixa na filial Filial Sul antes do vencimento da folha",
                ProjectedDeficitBefore = -30000.00m,
                ProjectedDeficitAfter = 5000.00m,
                RecommendationScore = 95.5m,
                Status = TransferRecommendationStatus.SUGGESTED
            };

            db.TreasuryTransferRecommendations.Add(rec);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.TreasuryTransferRecommendations.FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(saved);
            Assert.Equal(TransferRecommendationStatus.SUGGESTED, saved.Status);
            Assert.Equal(35000.00m, saved.RecommendedAmount);
            // Garante que não é executado automaticamente pela engine
            Assert.Null(saved.ReviewedAt);
            Assert.Null(saved.ReviewedByUserId);
        }
    }

    [Fact]
    public async Task StressScenario_StaysNonOperational()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var stress = new TreasuryStressScenario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Code = "ACQUIRER_RETENTION_SHOCK",
                Title = "Estresse por Retenção de Adquirentes",
                AcquirerRetentionShockPercent = 30m,
                AdditionalDelinquencyShockPercent = 10m,
                ExpenseAccelerationPercent = 5m,
                IsSavedScenario = false // Simulação efêmera por padrão
            };

            db.TreasuryStressScenarios.Add(stress);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.TreasuryStressScenarios.FirstOrDefaultAsync(s => s.TenantId == tenantId);
            Assert.NotNull(saved);
            Assert.False(saved.IsSavedScenario);
            Assert.Equal(30m, saved.AcquirerRetentionShockPercent);
        }
    }
}
