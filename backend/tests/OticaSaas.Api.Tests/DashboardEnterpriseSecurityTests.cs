using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class DashboardEnterpriseSecurityTests
{
    private sealed class MockPermissionEngine : IPermissionEngine
    {
        private readonly HashSet<string> _allowed;

        public MockPermissionEngine(IEnumerable<string> allowed)
        {
            _allowed = new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase);
        }

        public Task<AccessDecisionResult> EvaluateAsync(
            Guid tenantId,
            Guid userId,
            string permissionCode,
            EnforcementMode mode,
            CancellationToken cancellationToken = default)
        {
            var isAllowed = _allowed.Contains(permissionCode) || _allowed.Contains("*");
            return Task.FromResult(new AccessDecisionResult(
                Allowed: isAllowed,
                Mode: isAllowed ? "allow" : "deny",
                Reason: isAllowed ? null : "Denied by test policy",
                PermissionKey: permissionCode));
        }

        public Task InvalidateUserCacheAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task InvalidateProfileCacheAsync(Guid tenantId, Guid profileId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static (AppDbContext db, Guid tenantId, Guid userId, Guid branchId) CreateTestDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        var db = new AppDbContext(options);
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Tenants.Add(new Tenant
        {
            Id = tenantId,
            Name = "Ótica Teste",
            PilotTenantStatus = "active",
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.Branches.Add(new Branch
        {
            Id = branchId,
            TenantId = tenantId,
            Name = "Filial Matriz",
            Code = "MTZ",
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Vendedor Teste",
            Email = "vendedor@otica.com",
            PasswordHash = "hash",
            Status = "active",
            PrimaryBranchId = branchId,
            IsTenantDirector = false,
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.SaveChanges();
        return (db, tenantId, userId, branchId);
    }

    private static DashboardController CreateController(
        AppDbContext db,
        Guid tenantId,
        Guid userId,
        IEnumerable<string> permissions)
    {
        var permissionEngine = new MockPermissionEngine(permissions);
        var branchScopeResolver = new BranchScopeResolver(db, NullLogger<BranchScopeResolver>.Instance);
        var controller = new DashboardController(db, permissionEngine, branchScopeResolver);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new("user_id", userId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContext = new DefaultHttpContext();
        httpContext.User = principal;
        httpContext.Request.Headers["X-Tenant-Id"] = tenantId.ToString();
        httpContext.Request.Headers["X-User-Id"] = userId.ToString();

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        return controller;
    }

    [Fact]
    public async Task SellerSummary_UserWithDashboardView_WithoutRevenueAndGoals_OmitsSensitives()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_seller_summary_granularity");

        // Usuário tem dashboard.view e vendas (contagem), mas NÃO tem faturamento (dashboard.kpi.revenue.view) nem metas (sales.goals.view)
        var allowedPermissions = new[] { "dashboard.view", "sales.view", "dashboard.kpi.sales_count.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        // Inserir venda do vendedor
        db.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerUserId = userId,
            CreatedBy = userId,
            TotalAmount = 500m,
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await controller.SellerSummary(default);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var payload = okResult.Value;

        // Propriedades do payload
        var salesCountProp = payload?.GetType().GetProperty("salesTodayCount")?.GetValue(payload);
        var revenueProp = payload?.GetType().GetProperty("salesTodayRevenue")?.GetValue(payload);
        var targetAmountProp = payload?.GetType().GetProperty("targetAmount")?.GetValue(payload);
        var monthlyRevenueProp = payload?.GetType().GetProperty("monthlyRevenue")?.GetValue(payload);

        // salesTodayCount autorizado: deve retornar 1
        Assert.Equal(1, salesCountProp);
        // salesTodayRevenue NÃO autorizado: deve ser omitido (null), e NÃO 0m
        Assert.Null(revenueProp);
        // targetAmount e monthlyRevenue NÃO autorizados: devem ser omitidos (null)
        Assert.Null(targetAmountProp);
        Assert.Null(monthlyRevenueProp);
    }

    [Fact]
    public async Task Summary_UserWithoutFinancePermissions_ReturnsNullForProtectedKPIs()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_summary_granularity");

        // Usuário só tem permissão comercial básica de vendas
        var allowedPermissions = new[] { "dashboard.view", "dashboard.kpi.sales_count.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        var result = await controller.Summary(branchId, default);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var payload = okResult.Value;

        var financial = payload?.GetType().GetProperty("financial")?.GetValue(payload);
        var actualBalance = financial?.GetType().GetProperty("actualBalance")?.GetValue(financial);
        var expectedBalance = financial?.GetType().GetProperty("expectedBalance")?.GetValue(financial);
        var receivedToday = financial?.GetType().GetProperty("receivedToday")?.GetValue(financial);

        // Usuário sem permissões financeiras: todos os saldos protegidos devem ser null (indisponíveis) e não 0m
        Assert.Null(actualBalance);
        Assert.Null(expectedBalance);
        Assert.Null(receivedToday);
    }

    [Fact]
    public async Task Summary_UserAttemptingUnauthorizedBranch_ReturnsForbid()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_summary_branch_forbid");

        var unauthorizedBranchId = Guid.NewGuid();
        db.Branches.Add(new Branch
        {
            Id = unauthorizedBranchId,
            TenantId = tenantId,
            Name = "Filial Não Autorizada",
            Code = "NAU",
            CreatedAt = DateTimeOffset.UtcNow
        });

        // Configurar escopo de grupo restringindo apenas à branchId permitida
        db.UserScopes.Add(new UserScope
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            ScopeType = "branch",
            ScopeKey = branchId.ToString(),
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var allowedPermissions = new[] { "dashboard.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        var result = await controller.Summary(unauthorizedBranchId, default);
        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task Indicators_UserWithoutFinancialPermissions_OmitsFinancialTrendAndAccounts()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_indicators_no_finance");

        // Vendedor com acesso a vendas e OS
        var allowedPermissions = new[] { "dashboard.view", "sales.view", "os.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        var actionResult = await controller.Indicators(null, default);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var payload = okResult.Value!;

        var overdueTrend = payload.GetType().GetProperty("overdueTrend")?.GetValue(payload) as object[];
        var overdueAccounts = payload.GetType().GetProperty("overdueAccounts")?.GetValue(payload) as object[];

        // Usuário sem permissões financeiras recebe coleções vazias protegidas no payload
        Assert.NotNull(overdueTrend);
        Assert.Empty(overdueTrend);
        Assert.NotNull(overdueAccounts);
        Assert.Empty(overdueAccounts);
    }

    [Fact]
    public async Task Indicators_UserAttemptingUnauthorizedBranch_ReturnsForbid()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_indicators_branch_forbid");

        var unauthorizedBranchId = Guid.NewGuid();
        db.Branches.Add(new Branch
        {
            Id = unauthorizedBranchId,
            TenantId = tenantId,
            Name = "Filial Proibida",
            Code = "PRB",
            CreatedAt = DateTimeOffset.UtcNow
        });

        // Configurar escopo restrito apenas à branchId permitida
        db.UserScopes.Add(new UserScope
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            ScopeType = "branch",
            ScopeKey = branchId.ToString(),
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var allowedPermissions = new[] { "dashboard.view", "sales.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        var result = await controller.Indicators(unauthorizedBranchId, default);
        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task Indicators_PersonalSellerWithoutTeamView_FiltersBySellerResponsible()
    {
        var (db, tenantId, userId, branchId) = CreateTestDb("db_indicators_seller_responsible");

        var otherSellerId = Guid.NewGuid();

        // Venda do vendedor autenticado
        db.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerUserId = userId,
            CreatedBy = Guid.NewGuid(), // Criada por outro operador
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 250m
        });

        // Venda de outro vendedor
        db.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SellerUserId = otherSellerId,
            CreatedBy = otherSellerId,
            Status = "completed",
            SoldAt = DateTimeOffset.UtcNow,
            TotalAmount = 500m
        });

        await db.SaveChangesAsync();

        // Permissão de vendas pessoal, SEM reports.sales.view nem sales.view.all
        var allowedPermissions = new[] { "dashboard.view", "sales.view", "dashboard.kpi.sales_count.view" };
        var controller = CreateController(db, tenantId, userId, allowedPermissions);

        var actionResult = await controller.Indicators(null, default);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var payload = okResult.Value!;

        var kpis = payload.GetType().GetProperty("kpis")?.GetValue(payload) as object[];
        Assert.NotNull(kpis);
        Assert.NotEmpty(kpis);

        // O primeiro KPI deve ser "Minhas vendas hoje" com contagem 1 (apenas a sua venda, ignorando a de 500)
        var kpi1 = kpis[0];
        var label = kpi1.GetType().GetProperty("label")?.GetValue(kpi1)?.ToString();
        var value = kpi1.GetType().GetProperty("value")?.GetValue(kpi1)?.ToString();

        Assert.Equal("Minhas vendas hoje", label);
        Assert.Equal("1", value);
    }
}
