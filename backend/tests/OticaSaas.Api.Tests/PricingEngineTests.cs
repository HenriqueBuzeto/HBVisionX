using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Pricing;
using OticaSaas.Application.Services.Pricing.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PricingEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task SimulatePriceAndDiscount_ClosedNumericScenario_AvoidsDoubleDiscountDeduction()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Cenário Numérico Homologado:
        // Preço Bruto = R$ 2.000,00 | Desconto Comercial = R$ 200,00 -> Preço Líquido = R$ 1.800,00
        // Cost Basis Projetado = R$ 900,00 | Tributos (10%) = R$ 180,00 | Comissão (5%) = R$ 90,00 | MDR (4.5% 10x) = R$ 81,00
        // Contribuição Projetada = 1.800 - 900 - 180 - 90 - 81 = R$ 549,00 (30.50%)

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);

            var req = new PricingSimulationRequestDto(
                TenantId: tenantId,
                BranchId: null,
                CustomerId: customerId,
                SaleDraftId: Guid.NewGuid(),
                Items: new List<PricingItemInputDto>
                {
                    new PricingItemInputDto("ARMACAO-01", "Armação Premium", PricingLineType.FRAME, 2000.00m, 1, 0m, 900.00m)
                },
                PaymentPlan: new PricingPaymentPlanInputDto("CREDIT_CARD", 10, "CIELO"),
                OrderDiscount: 200.00m,
                CampaignDiscount: 0m
            );

            var result = await pricingEngine.SimulatePriceAndDiscountAsync(req);

            Assert.NotNull(result);
            Assert.Equal(2000.00m, result.GrossListPrice);
            Assert.Equal(200.00m, result.TotalDiscountAmount);
            Assert.Equal(1800.00m, result.NetSellingPrice); // Garante que o desconto NÃO foi deduzido duas vezes
            Assert.Equal(900.00m, result.EstimatedCostBasis);
            Assert.Equal(81.00m, result.EstimatedPaymentCosts); // 4.5% de 1.800
            Assert.Equal(549.00m, result.ProjectedContributionAmount);
            Assert.Equal(30.50m, result.ProjectedMarginPercent);
            Assert.Equal(PricingDecision.APPROVED, result.Decision);
            Assert.NotNull(result.InputHash);
        }
    }

    [Fact]
    public async Task InputHash_ChangesWhenPaymentPlanOrItemsChange_PreventingStaleApprovalReuse()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var draftId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);

            var items = new List<PricingItemInputDto>
            {
                new PricingItemInputDto("ARMACAO-01", "Armação", PricingLineType.FRAME, 1000.00m, 1, 0m, 400.00m)
            };

            // Simulação 1: Cartão 10x
            var req1 = new PricingSimulationRequestDto(tenantId, null, customerId, draftId, items, new PricingPaymentPlanInputDto("CREDIT_CARD", 10), 100.00m);
            var res1 = await pricingEngine.SimulatePriceAndDiscountAsync(req1);

            // Simulação 2: Alterado para PIX (mesmo draft e mesmo cliente)
            var req2 = new PricingSimulationRequestDto(tenantId, null, customerId, draftId, items, new PricingPaymentPlanInputDto("PIX", 1), 100.00m);
            var res2 = await pricingEngine.SimulatePriceAndDiscountAsync(req2);

            // Valida que a mudança na condição econômica gera hashes completamente diferentes (Stale Prevention)
            Assert.NotEqual(res1.InputHash, res2.InputHash);
        }
    }

    [Fact]
    public async Task PaymentMethod_PixVS10xCard_ProducesDifferentMarginResult()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);

            var items = new List<PricingItemInputDto>
            {
                new PricingItemInputDto("ARMACAO-01", "Armação", PricingLineType.FRAME, 1000.00m, 1, 0m, 400.00m)
            };

            // Simulação PIX (0.5% taxa)
            var reqPix = new PricingSimulationRequestDto(tenantId, null, customerId, null, items, new PricingPaymentPlanInputDto("PIX", 1), 100.00m);
            var resPix = await pricingEngine.SimulatePriceAndDiscountAsync(reqPix);

            // Simulação Cartão 10x (4.5% taxa)
            var reqCard10x = new PricingSimulationRequestDto(tenantId, null, customerId, null, items, new PricingPaymentPlanInputDto("CREDIT_CARD", 10), 100.00m);
            var resCard10x = await pricingEngine.SimulatePriceAndDiscountAsync(reqCard10x);

            // PIX deve ter custos de pagamento menores e contribuição maior que Cartão 10x
            Assert.True(resPix.EstimatedPaymentCosts < resCard10x.EstimatedPaymentCosts);
            Assert.True(resPix.ProjectedContributionAmount > resCard10x.ProjectedContributionAmount);
        }
    }

    [Fact]
    public async Task ReconcileSaleProfitability_ClosedNumericScenario_CalculatesVarianceDecomposition()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var snapshotId = Guid.NewGuid();

        // Cenário Numérico Pós-Venda:
        // Projetado: R$ 549,00
        // Realizado: Receita R$ 1.800 | CMV Histórico R$ 920 | Tributo R$ 148 | Comissão R$ 92 | MDR R$ 85
        // Contribuição Realizada = 1.800 - 920 - 148 - 92 - 85 = R$ 555,00
        // Margin Variance Amount = 555 - 549 = + R$ 6,00

        using (var db = CreateDbContext(dbName))
        {
            var snapshot = new PricingDecisionSnapshot
            {
                Id = snapshotId,
                TenantId = tenantId,
                CustomerId = Guid.NewGuid(),
                PolicyRevisionId = Guid.NewGuid(),
                GrossListPrice = 2000.00m,
                NetSellingPrice = 1800.00m,
                ProjectedContributionAmount = 549.00m
            };

            db.PricingDecisionSnapshots.Add(snapshot);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var pricingEngine = new PricingEngineService(db, NullLogger<PricingEngineService>.Instance);

            var reconcReq = new SaleReconciliationRequestDto(
                TenantId: tenantId,
                SaleId: saleId,
                PricingDecisionSnapshotId: snapshotId,
                RealizedNetSellingPrice: 1800.00m,
                RealizedHistoricalCogs: 920.00m,
                RealizedTaxes: 148.00m,
                RealizedCommission: 92.00m,
                RealizedPaymentCosts: 85.00m
            );

            var profit = await pricingEngine.ReconcileSaleProfitabilityAsync(reconcReq);

            Assert.NotNull(profit);
            Assert.Equal(555.00m, profit.RealizedContributionAmount);
            Assert.Equal(6.00m, profit.MarginVarianceAmount);
        }
    }
}
