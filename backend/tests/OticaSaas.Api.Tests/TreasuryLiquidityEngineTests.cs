using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Treasury;
using OticaSaas.Application.Services.Treasury.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class TreasuryLiquidityEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CalculateLiquidity_ClosedNumericScenarioD7_CalculatesCorrectly()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var asOfDate = new DateOnly(2026, 9, 1);

        using (var db = CreateDbContext(dbName))
        {
            var policy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PolicyName = "Caixa Mínimo 45k",
                Scope = PolicyScope.BRANCH,
                MinimumCashAmount = 45000.00m,
                PriorityOrder = 1
            };

            db.TreasuryLiquidityPolicies.Add(policy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var req = new TreasuryLiquidityCalculationRequestDto(tenantId, branchId, asOfDate, 7);

            var res = await engine.CalculateLiquidityAsync(req);

            Assert.NotNull(res);
            Assert.Equal(7, res.DailyCurve.Count);
            Assert.Equal(45000.00m, res.EffectiveMinimumCashPolicy);
            Assert.NotNull(res.SnapshotDataHash);
            Assert.Equal(64, res.SnapshotDataHash.Length);

            var day1 = res.DailyCurve.First(d => d.DayIndex == 1);
            Assert.Equal(LiquidityHorizon.D1, day1.Horizon);
        }
    }

    [Fact]
    public async Task GapMeasuredAgainstMinimumCashTarget_NotJustZero()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var asOfDate = new DateOnly(2026, 9, 1);

        using (var db = CreateDbContext(dbName))
        {
            // Caixa mínimo exigido de 120.000 (Saldo atual é 100.000)
            var policy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Scope = PolicyScope.BRANCH,
                MinimumCashAmount = 120000.00m,
                PriorityOrder = 1
            };

            db.TreasuryLiquidityPolicies.Add(policy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var req = new TreasuryLiquidityCalculationRequestDto(tenantId, branchId, asOfDate, 5);

            var res = await engine.CalculateLiquidityAsync(req);

            var day1 = res.DailyCurve.First(d => d.DayIndex == 1);
            // Mesmo com saldo positivo (ex.: ~102k), deve sinalizar DEFICIT contra a meta de 120k
            Assert.True(day1.NetDeficitOrSurplus < 0);
            Assert.Equal(LiquidityStatus.DEFICIT, day1.Status);
        }
    }

    [Fact]
    public async Task ProbableInflow_DoesNotEnterConfirmedLiquidity()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var asOfDate = new DateOnly(2026, 9, 1);

        using (var db = CreateDbContext(dbName))
        {
            var recPending = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                DueDate = asOfDate,
                Amount = 50000.00m,
                Status = "PENDING" // Entradas prováveis
            };

            db.FinancialReceivables.Add(recPending);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var req = new TreasuryLiquidityCalculationRequestDto(tenantId, null, asOfDate, 1);

            var res = await engine.CalculateLiquidityAsync(req);
            var day1 = res.DailyCurve.First();

            Assert.Equal(0m, day1.ConfirmedInflows);
            Assert.Equal(50000.00m, day1.ProbableInflows);
            // Confirmed Liquidity não deve incorporar os 50k prováveis
            Assert.True(day1.LiquidityExpected > day1.LiquidityConfirmed);
        }
    }

    [Fact]
    public async Task StressSimulation_AppliesShocks_WithoutMutatingDatabase()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var asOfDate = new DateOnly(2026, 9, 1);

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            var stressReq = new TreasuryStressRequestDto(
                AcquirerRetentionShockPercent: 30m,
                AdditionalDelinquencyShockPercent: 15m,
                ExpenseAccelerationPercent: 10m
            );

            var req = new TreasuryLiquidityCalculationRequestDto(tenantId, null, asOfDate, 7, StressRequest: stressReq);

            var res = await engine.CalculateLiquidityAsync(req);

            Assert.True(res.IsStressSimulation);
            var day1 = res.DailyCurve.First();
            Assert.True(day1.LiquidityStressed < day1.LiquidityExpected);

            // Garante que nada foi gravado na tabela de cenários
            var savedStressCount = await db.TreasuryStressScenarios.CountAsync();
            Assert.Equal(0, savedStressCount);
        }
    }

    [Fact]
    public async Task DeterministicPolicyResolution_BranchOverCorporatePriority()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var corpPolicy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = null,
                Scope = PolicyScope.TENANT_CORPORATE,
                MinimumCashAmount = 200000.00m,
                PriorityOrder = 2
            };

            var branchPolicy = new TreasuryLiquidityPolicy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Scope = PolicyScope.BRANCH,
                MinimumCashAmount = 30000.00m,
                PriorityOrder = 1
            };

            db.TreasuryLiquidityPolicies.Add(corpPolicy);
            db.TreasuryLiquidityPolicies.Add(branchPolicy);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new TreasuryLiquidityEngineService(db, NullLogger<TreasuryLiquidityEngineService>.Instance);
            
            // Quando a consulta informa BranchId, a política da Filial (30k) deve preceder a Corporativa (200k)
            var resolvedBranchPol = await engine.ResolveLiquidityPolicyAsync(tenantId, branchId);
            Assert.NotNull(resolvedBranchPol);
            Assert.Equal(30000.00m, resolvedBranchPol.MinimumCashAmount);

            // Quando BranchId é nulo, a Corporativa (200k) é resolvida
            var resolvedCorpPol = await engine.ResolveLiquidityPolicyAsync(tenantId, null);
            Assert.NotNull(resolvedCorpPol);
            Assert.Equal(200000.00m, resolvedCorpPol.MinimumCashAmount);
        }
    }
}
