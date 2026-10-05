using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Clv;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ClvApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task GetProfile_ReturnsConsolidatedTenantWideProfile()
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
                HistoricalNetContribution = 6000.00m,
                ProjectedClv = 12000.00m,
                RfmRecencyScore = 5,
                RfmFrequencyScore = 4,
                RfmMonetaryScore = 5,
                Segment = RfmSegment.CHAMPION,
                NetProfitMarginPercent = 25.0m,
                ConfidenceLevel = ClvConfidence.HIGH
            };

            db.CustomerClvProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var clvEngine = new CustomerClvEngineService(db, NullLogger<CustomerClvEngineService>.Instance);
            var controller = new CustomerClvController(db, clvEngine);

            var actionResult = await controller.GetProfile(customerId, tenantId, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.NotNull(okResult.Value);
        }
    }

    [Fact]
    public async Task ConvertOpportunity_ValidatesSameCustomerSale_AndIsIdempotent()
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
                HistoricalNetContribution = 1000m,
                ProjectedClv = 2000m
            };

            var opp = new CustomerLifecycleOpportunity
            {
                Id = oppId,
                TenantId = tenantId,
                CustomerId = customerId,
                ClvProfileId = profile.Id,
                OpportunityType = OpportunityType.CONTACT_LENS_REPLENISHMENT,
                Status = OpportunityStatus.OPEN,
                SourceEntityId = "ORDER-LENS-123",
                IdempotencyKey = "IDEM-CONVERT-123"
            };

            var sale = new FinancialReceivable
            {
                Id = saleId,
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 1800.00m,
                PaidAmount = 1800.00m,
                Status = "PAID"
            };

            db.CustomerClvProfiles.Add(profile);
            db.CustomerLifecycleOpportunities.Add(opp);
            db.FinancialReceivables.Add(sale);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var clvEngine = new CustomerClvEngineService(db, NullLogger<CustomerClvEngineService>.Instance);
            var controller = new CustomerClvController(db, clvEngine);

            // Primeira conversão
            var actionResult1 = await controller.ConvertOpportunity(customerId, oppId, tenantId, saleId, default);
            var okResult1 = Assert.IsType<OkObjectResult>(actionResult1);

            var savedOpp = await db.CustomerLifecycleOpportunities.FirstAsync(o => o.Id == oppId);
            Assert.Equal(OpportunityStatus.CONVERTED, savedOpp.Status);
            Assert.Equal(saleId, savedOpp.ConvertedSaleId);
            Assert.Equal(1800.00m, savedOpp.ConvertedRevenueAmount);

            // Segunda conversão (Idempotente)
            var actionResult2 = await controller.ConvertOpportunity(customerId, oppId, tenantId, saleId, default);
            var okResult2 = Assert.IsType<OkObjectResult>(actionResult2);
        }
    }
}
