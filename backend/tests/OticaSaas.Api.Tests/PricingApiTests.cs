using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Pricing;
using OticaSaas.Application.Services.Pricing.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PricingApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task SimulatePrice_IsEphemeralAndDoesNotPersistInDatabase()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);
            var controller = new CommercialPricingController(db, pricingEngine);

            var req = new PricingSimulationRequestDto(
                TenantId: tenantId,
                BranchId: branchId,
                CustomerId: customerId,
                SaleDraftId: Guid.NewGuid(),
                Items: new List<PricingItemInputDto>
                {
                    new PricingItemInputDto("LENTE-01", "Lente Multifocal", PricingLineType.LENS, 1500.00m, 1, 0m, 400.00m)
                },
                PaymentPlan: new PricingPaymentPlanInputDto("PIX", 1),
                OrderDiscount: 150.00m
            );

            var actionResult = await controller.SimulatePrice(branchId, tenantId, req, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.NotNull(okResult.Value);

            // Valida que nenhuma entidade foi gravada no banco (Efêmero)
            Assert.Equal(0, await db.PricingDecisionSnapshots.CountAsync());
        }
    }

    [Fact]
    public async Task SubmitDiscountExceptionForApproval_CreatesApprovalRequestAndSnapshot()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var draftId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);
            var controller = new CommercialPricingController(db, pricingEngine);

            // Desconto excessivo de R$ 900 num item de R$ 1.000 com custo R$ 400 (Viola margem e gera abaixo do custo)
            var req = new PricingSimulationRequestDto(
                TenantId: tenantId,
                BranchId: branchId,
                CustomerId: customerId,
                SaleDraftId: draftId,
                Items: new List<PricingItemInputDto>
                {
                    new PricingItemInputDto("ARMACAO-01", "Armação Premium", PricingLineType.FRAME, 1000.00m, 1, 0m, 400.00m)
                },
                PaymentPlan: new PricingPaymentPlanInputDto("CREDIT_CARD", 1),
                OrderDiscount: 900.00m
            );

            var actionResult = await controller.SubmitDiscountExceptionForApproval(branchId, tenantId, req, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            // Garante que a solicitação de aprovação foi criada no banco
            var approvalReq = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalReq);
            Assert.Equal("PRICING_DISCOUNT_EXCEPTION", approvalReq.SourceEntityType);

            // Garante que o snapshot auditável de decisão foi gravado
            var snapshot = await db.PricingDecisionSnapshots.FirstOrDefaultAsync(s => s.TenantId == tenantId);
            Assert.NotNull(snapshot);
            Assert.Equal(PricingSnapshotType.APPROVAL_REQUESTED, snapshot.SnapshotType);
        }
    }
}
