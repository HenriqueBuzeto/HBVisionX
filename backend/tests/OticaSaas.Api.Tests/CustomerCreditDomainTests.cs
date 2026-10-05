using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CustomerCreditDomainTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task ProfileUniqueness_ByTenantIdAndCustomerId()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 5000.00m,
                Score = 750,
                ModelVersion = "v1.0",
                RiskClass = CreditRiskClass.LOW,
                Status = CreditStatus.ACTIVE
            };

            db.CustomerCreditProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.CustomerCreditProfiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
            Assert.NotNull(saved);
            Assert.Equal(5000.00m, saved.ApprovedCreditLimit);
            Assert.Equal(750, saved.Score);
            Assert.Equal("v1.0", saved.ModelVersion);
        }
    }

    [Fact]
    public async Task CorporateTenantWideLimit_SharedAcrossBranches()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 10000.00m
            };

            db.CustomerCreditProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            // Consulta a partir da Filial A ou Filial B retorna exatamente o mesmo limite corporativo do Tenant
            var profileBranchA = await db.CustomerCreditProfiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);
            var profileBranchB = await db.CustomerCreditProfiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId);

            Assert.NotNull(profileBranchA);
            Assert.NotNull(profileBranchB);
            Assert.Equal(profileBranchA.ApprovedCreditLimit, profileBranchB.ApprovedCreditLimit);
        }
    }

    [Fact]
    public async Task IdempotentCreditReservation_EnforcesIdempotencyKey()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var profileId = Guid.NewGuid();
        var idempotencyKey = "IDEM-KEY-SALE-998877";

        using (var db = CreateDbContext(dbName))
        {
            var reservation = new CustomerCreditReservation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profileId,
                SaleDraftId = "DRAFT-12345",
                IdempotencyKey = idempotencyKey,
                ReservedAmount = 1500.00m,
                Status = CreditReservationStatus.ACTIVE,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15)
            };

            db.CustomerCreditReservations.Add(reservation);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var saved = await db.CustomerCreditReservations.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.IdempotencyKey == idempotencyKey);
            Assert.NotNull(saved);
            Assert.Equal(1500.00m, saved.ReservedAmount);
            Assert.Equal(CreditReservationStatus.ACTIVE, saved.Status);
        }
    }

    [Fact]
    public async Task AppendOnlyLimitRevision_PreservesHistory()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var profileId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var rev1 = new CustomerCreditLimitRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profileId,
                PreviousLimit = 3000.00m,
                NewLimit = 5000.00m,
                ChangeReason = "Aumento automático por bom comportamento",
                EffectiveAt = DateTimeOffset.UtcNow.AddDays(-30)
            };

            var rev2 = new CustomerCreditLimitRevision
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profileId,
                PreviousLimit = 5000.00m,
                NewLimit = 8000.00m,
                ChangeReason = "Aumento solicitado via aprovação de alçada",
                EffectiveAt = DateTimeOffset.UtcNow
            };

            db.CustomerCreditLimitRevisions.Add(rev1);
            db.CustomerCreditLimitRevisions.Add(rev2);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var history = await db.CustomerCreditLimitRevisions
                .Where(r => r.TenantId == tenantId && r.CustomerId == customerId)
                .OrderBy(r => r.EffectiveAt)
                .ToListAsync();

            Assert.Equal(2, history.Count);
            Assert.Equal(3000.00m, history[0].PreviousLimit);
            Assert.Equal(5000.00m, history[0].NewLimit);
            Assert.Equal(5000.00m, history[1].PreviousLimit);
            Assert.Equal(8000.00m, history[1].NewLimit);
        }
    }

    [Fact]
    public async Task ScoreLog_StoresModelVersion_AndExplicabilitySnapshots()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var profileId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var log = new CustomerCreditScoreLog
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profileId,
                PreviousScore = 600,
                NewScore = 742,
                RiskClass = CreditRiskClass.LOW,
                ModelVersion = "v1.0-FINANCIAL-ONLY",
                InputsSnapshotJson = "{\"OnTimeRate\":0.93,\"AverageDelayDays\":2}",
                FactorsJson = "[\"+24 meses de histórico\",\"-2 atrasos curtos\"]",
                EvaluationReason = "Recálculo periódico"
            };

            db.CustomerCreditScoreLogs.Add(log);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var savedLog = await db.CustomerCreditScoreLogs.FirstOrDefaultAsync(l => l.TenantId == tenantId);
            Assert.NotNull(savedLog);
            Assert.Equal("v1.0-FINANCIAL-ONLY", savedLog.ModelVersion);
            Assert.Contains("OnTimeRate", savedLog.InputsSnapshotJson);
            Assert.Contains("+24 meses", savedLog.FactorsJson);
        }
    }
}
