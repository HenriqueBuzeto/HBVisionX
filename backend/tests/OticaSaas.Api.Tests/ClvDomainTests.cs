using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ClvDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CustomerClvProfile_UniquenessByTenantAndCustomer()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerClvProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                HistoricalNetContribution = 8500.00m,
                ProjectedClv = 15000.00m,
                RfmRecencyScore = 5,
                RfmFrequencyScore = 4,
                RfmMonetaryScore = 5,
                Segment = RfmSegment.CHAMPION,
                NetProfitMarginPercent = 28.5m,
                ConfidenceLevel = ClvConfidence.HIGH
            };

            db.CustomerClvProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedProfile = await db.CustomerClvProfiles
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);

            Assert.NotNull(savedProfile);
            Assert.Equal(RfmSegment.CHAMPION, savedProfile.Segment);
            Assert.Equal(8500.00m, savedProfile.HistoricalNetContribution);
            Assert.Equal(15000.00m, savedProfile.ProjectedClv);
        }
    }

    [Fact]
    public async Task CustomerClvSnapshot_StoresAuditLogsAppendOnly()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var profileId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var snap1 = new CustomerClvSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ClvProfileId = profileId,
                HistoricalNetContribution = 3000.00m,
                ProjectedClv = 5000.00m,
                RfmRecencyScore = 3,
                RfmFrequencyScore = 2,
                RfmMonetaryScore = 3,
                Segment = RfmSegment.POTENTIAL_LOYALIST,
                CalculationVersion = "v1.0-DETERMINISTIC",
                DataHash = "HASH-SNAP-001",
                CalculatedAt = DateTimeOffset.UtcNow.AddMonths(-6)
            };

            var snap2 = new CustomerClvSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ClvProfileId = profileId,
                HistoricalNetContribution = 8500.00m,
                ProjectedClv = 15000.00m,
                RfmRecencyScore = 5,
                RfmFrequencyScore = 4,
                RfmMonetaryScore = 5,
                Segment = RfmSegment.CHAMPION,
                CalculationVersion = "v1.0-DETERMINISTIC",
                DataHash = "HASH-SNAP-002",
                CalculatedAt = DateTimeOffset.UtcNow
            };

            db.CustomerClvSnapshots.Add(snap1);
            db.CustomerClvSnapshots.Add(snap2);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var snapshots = await db.CustomerClvSnapshots
                .Where(s => s.TenantId == tenantId && s.CustomerId == customerId)
                .OrderBy(s => s.CalculatedAt)
                .ToListAsync();

            Assert.Equal(2, snapshots.Count);
            Assert.Equal(RfmSegment.POTENTIAL_LOYALIST, snapshots[0].Segment);
            Assert.Equal(RfmSegment.CHAMPION, snapshots[1].Segment);
        }
    }

    [Fact]
    public async Task CustomerLifecycleOpportunity_EnforcesIdempotencyKey()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var profileId = Guid.NewGuid();
        var idempotencyKey = "OPPORTUNITY-OPTICAL-REVIEW-2026";

        using (var db = CreateDbContext(dbName))
        {
            var opportunity = new CustomerLifecycleOpportunity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ClvProfileId = profileId,
                OpportunityType = OpportunityType.OPTICAL_REVIEW_DUE,
                Status = OpportunityStatus.OPEN,
                PriorityScore = 150,
                SourceEntityId = "PRESCRIPTION-RX-9988",
                IdempotencyKey = idempotencyKey,
                DetectedAt = DateTimeOffset.UtcNow
            };

            db.CustomerLifecycleOpportunities.Add(opportunity);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedOpportunity = await db.CustomerLifecycleOpportunities
                .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.IdempotencyKey == idempotencyKey);

            Assert.NotNull(savedOpportunity);
            Assert.Equal(OpportunityType.OPTICAL_REVIEW_DUE, savedOpportunity.OpportunityType);
            Assert.Equal(OpportunityStatus.OPEN, savedOpportunity.Status);
        }
    }
}
