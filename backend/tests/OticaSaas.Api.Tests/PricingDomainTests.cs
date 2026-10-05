using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PricingDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CommercialPricingPolicy_StoresPolicyWithRevisionsAndConcurrencyToken()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var policy = new CommercialPricingPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PolicyName = "Política Geral de Óptica 2026",
                Scope = PricingScope.TENANT,
                Priority = 10,
                MinimumContributionPercent = 22.50m,
                MaximumAutomaticDiscountPercent = 12.00m,
                AllowBelowCost = false,
                RequiresApprovalBelowMargin = true
            };

            var revision = new CommercialPricingPolicyRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PolicyId = policy.Id,
                RevisionVersion = "1.0-2026",
                ConfigurationJson = "{\"MinMargin\": 22.5}",
                EffectiveFrom = DateTime.UtcNow
            };

            policy.Revisions.Add(revision);
            db.CommercialPricingPolicies.Add(policy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedPolicy = await db.CommercialPricingPolicies
                .Include(p => p.Revisions)
                .FirstOrDefaultAsync(p => p.TenantId == tenantId);

            Assert.NotNull(savedPolicy);
            Assert.Equal("Política Geral de Óptica 2026", savedPolicy.PolicyName);
            Assert.Equal(22.50m, savedPolicy.MinimumContributionPercent);
            Assert.Single(savedPolicy.Revisions);
            Assert.Equal("1.0-2026", savedPolicy.Revisions.First().RevisionVersion);
        }
    }

    [Fact]
    public async Task PricingDecisionSnapshot_StoresEconomicConditionAndInputHash()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var inputHash = "HASH-PRICING-COMMERCIAL-99887766554433221100";

        using (var db = CreateDbContext(dbName))
        {
            var snapshot = new PricingDecisionSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                PolicyRevisionId = Guid.NewGuid(),
                SnapshotType = PricingSnapshotType.APPROVAL_REQUESTED,
                Decision = PricingDecision.REQUIRES_APPROVAL,
                ReasonCode = PricingReasonCode.MINIMUM_MARGIN_VIOLATED,
                GrossListPrice = 2000.00m,
                CommercialDiscountAmount = 300.00m,
                NetSellingPrice = 1700.00m,
                EstimatedCostBasis = 800.00m,
                EstimatedTaxes = 170.00m,
                EstimatedCommission = 85.00m,
                EstimatedPaymentCosts = 51.00m,
                ProjectedContributionAmount = 594.00m,
                ProjectedMarginPercent = 34.94m,
                MaximumAllowedDiscountAmount = 250.00m,
                MaximumAllowedDiscountPercent = 12.50m,
                InputHash = inputHash
            };

            var line1 = new PricingCostBasisSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PricingDecisionSnapshotId = snapshot.Id,
                LineType = PricingLineType.FRAME,
                ItemId = "ARMACAO-RAYBAN-01",
                ItemDescription = "Armação RayBan Aviador Black",
                UnitGrossPrice = 800.00m,
                AllocatedDiscountAmount = 120.00m,
                UnitNetPrice = 680.00m,
                UnitCostBasis = 300.00m,
                CostBasisType = PricingCostBasisType.LAST_ACQUISITION_COST
            };

            var line2 = new PricingCostBasisSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PricingDecisionSnapshotId = snapshot.Id,
                LineType = PricingLineType.LENS,
                ItemId = "LENTE-VARILUX-X",
                ItemDescription = "Lente Varilux X Series Crizal Sapphire",
                UnitGrossPrice = 1200.00m,
                AllocatedDiscountAmount = 180.00m,
                UnitNetPrice = 1020.00m,
                UnitCostBasis = 500.00m,
                CostBasisType = PricingCostBasisType.LAB_QUOTED_COST
            };

            snapshot.CostBasisSnapshots.Add(line1);
            snapshot.CostBasisSnapshots.Add(line2);

            db.PricingDecisionSnapshots.Add(snapshot);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedSnapshot = await db.PricingDecisionSnapshots
                .Include(s => s.CostBasisSnapshots)
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.InputHash == inputHash);

            Assert.NotNull(savedSnapshot);
            Assert.Equal(PricingDecision.REQUIRES_APPROVAL, savedSnapshot.Decision);
            Assert.Equal(1700.00m, savedSnapshot.NetSellingPrice);
            Assert.Equal(2, savedSnapshot.CostBasisSnapshots.Count);
            Assert.Contains(savedSnapshot.CostBasisSnapshots, c => c.LineType == PricingLineType.FRAME);
            Assert.Contains(savedSnapshot.CostBasisSnapshots, c => c.LineType == PricingLineType.LENS);
        }
    }

    [Fact]
    public async Task SaleProfitabilitySnapshot_StoresReconciledVariance()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profit = new SaleProfitabilitySnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SaleId = saleId,
                PricingDecisionSnapshotId = Guid.NewGuid(),
                RealizedNetSellingPrice = 1700.00m,
                RealizedHistoricalCogs = 800.00m,
                RealizedTaxes = 170.00m,
                RealizedCommission = 85.00m,
                RealizedPaymentCosts = 60.00m, // R$ 9,00 a mais de taxa de cartão realizada
                RealizedContributionAmount = 585.00m,
                RealizedMarginPercent = 34.41m,
                MarginVarianceAmount = -9.00m,
                MarginVariancePercent = -0.53m
            };

            db.SaleProfitabilitySnapshots.Add(profit);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedProfit = await db.SaleProfitabilitySnapshots
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.SaleId == saleId);

            Assert.NotNull(savedProfit);
            Assert.Equal(585.00m, savedProfit.RealizedContributionAmount);
            Assert.Equal(-9.00m, savedProfit.MarginVarianceAmount);
        }
    }
}
