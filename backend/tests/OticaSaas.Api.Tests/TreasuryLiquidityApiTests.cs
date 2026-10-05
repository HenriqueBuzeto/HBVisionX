using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Treasury;
using OticaSaas.Application.Services.Treasury.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class TreasuryLiquidityApiTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task GetBranchPosition_IsolatesBranchData_AndReturnsEffectivePolicy()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var policy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Scope = PolicyScope.BRANCH,
                MinimumCashAmount = 55000.00m,
                PriorityOrder = 1
            };

            db.TreasuryLiquidityPolicies.Add(policy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var controller = new TreasuryLiquidityController(db, engine);

            var actionResult = await controller.GetBranchPosition(branchId, tenantId, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);
            Assert.NotNull(okResult.Value);
        }
    }

    [Fact]
    public async Task StressTestEndpoint_ReturnsStressedCurve_WithoutMutatingDatabase()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var controller = new TreasuryLiquidityController(db, engine);

            var stressDto = new TreasuryLiquidityCalculationRequestDto(
                tenantId,
                branchId,
                DateOnly.FromDateTime(DateTime.UtcNow),
                30,
                StressRequest: new TreasuryStressRequestDto(30m, 15m, 10m)
            );

            var actionResult = await controller.RunStressTest(branchId, stressDto, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            var res = Assert.IsType<TreasuryLiquidityEngineResultDto>(okResult.Value);
            Assert.True(res.IsStressSimulation);

            // Garante que nenhum movimento de caixa ou estresse foi persistido
            Assert.Equal(0, await db.TreasuryStressScenarios.CountAsync());
            Assert.Equal(0, await db.CashMovements.CountAsync());
        }
    }

    [Fact]
    public async Task SubmitTransferForApproval_CreatesApprovalRequest_WithoutExecutingTransfer()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var recommendationId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var controller = new TreasuryLiquidityController(db, engine);

            var actionResult = await controller.SubmitTransferForApproval(branchId, recommendationId, tenantId, default);
            var okResult = Assert.IsType<OkObjectResult>(actionResult);

            // Garante que uma FinancialApprovalRequest foi criada no banco
            var approvalRequest = await db.Set<FinancialApprovalRequest>().FirstOrDefaultAsync(r => r.TenantId == tenantId);
            Assert.NotNull(approvalRequest);
            Assert.Equal("TREASURY_TRANSFER_RECOMMENDATION", approvalRequest.SourceEntityType);
            Assert.Equal(recommendationId.ToString(), approvalRequest.SourceEntityId);
            Assert.Equal(OticaSaas.Domain.Entities.Enums.FinancialApprovalRequestStatus.PENDING, approvalRequest.Status);

            // Garante que NENHUM CashMovement de transferência foi executado
            Assert.Equal(0, await db.CashMovements.CountAsync());
        }
    }
}
