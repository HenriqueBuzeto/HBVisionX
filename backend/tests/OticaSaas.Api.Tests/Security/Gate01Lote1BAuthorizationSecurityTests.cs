using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Controllers.OS;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Application.Services.Collection;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.Security;

public sealed class Gate01Lote1BAuthorizationSecurityTests
{
    private static readonly HashSet<string> LegitimatePublicOrWebhookControllers = new(StringComparer.Ordinal)
    {
        "AuthController",
        "CustomerAuthController",
        "HealthController",
        "PublicTrackingController",
        "CustomerTrackingController", // Public OS tracking by trackingCode with rate limiter
        "CustomerDocumentController", // Public tracking document download with PublicTrackingRateLimiter
        "PublicPlansController",
        "PublicSignupController",
        "AsaasWebhookController",
        "InfinitePayWebhookController",
        "AdminDemoController" // Protected by explicit DemoData:AdminKey + non-production fail-closed guard
    };

    private static readonly Type[] PriorityHardenedControllers =
    {
        typeof(FinancialController),
        typeof(AdminDataMigrationsController),
        typeof(OpticalServiceOrdersController),
        typeof(PurchaseOrdersController),
        typeof(QuotesController),
        typeof(SupplierInvoicesController),
        typeof(CollectionController),
        typeof(BillingController),
        typeof(CustomerClvController),
        typeof(FinancialBudgetController),
        typeof(FinancialForecastController),
        typeof(TreasuryLiquidityController),
        typeof(CommunicationDashboardController),
        typeof(FinancialReportsHubController),
        typeof(StockController),
        typeof(CustomerTagsController),
        typeof(InventoryController),
        typeof(AdminBackupController),
        typeof(SystemHealthController),
        typeof(HardeningController)
    };

    [Fact]
    public void Architecture_NoStaffController_MayUseHardcodedAdministradorRole()
    {
        var apiAssembly = typeof(FinancialController).Assembly;
        var controllers = apiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

        var violations = new List<string>();
        foreach (var ctrl in controllers)
        {
            var attrs = ctrl.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .Concat(ctrl.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .SelectMany(m => m.GetCustomAttributes<AuthorizeAttribute>(inherit: true)));

            foreach (var attr in attrs)
            {
                if (!string.IsNullOrWhiteSpace(attr.Roles) &&
                    attr.Roles.Contains("administrador", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{ctrl.Name} uses hardcoded Roles=\"{attr.Roles}\"");
                }
            }
        }

        violations.Should().BeEmpty("staff controllers must use canonical [RequirePermission] or [InternalAdminAuthorize], never hardcoded Roles=\"administrador\"");
    }

    [Fact]
    public void Architecture_AllNonPublicBusinessControllers_MustDeclareAuthorization()
    {
        var apiAssembly = typeof(FinancialController).Assembly;
        var controllers = apiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

        var unprotected = new List<string>();
        foreach (var ctrl in controllers)
        {
            if (LegitimatePublicOrWebhookControllers.Contains(ctrl.Name))
                continue;

            var classProtected = ctrl.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any()
                || ctrl.GetCustomAttributes<InternalAdminAuthorizeAttribute>(inherit: true).Any();

            var classAllowAnon = ctrl.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any();
            var actions = ctrl.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any());

            foreach (var action in actions)
            {
                var actionAllowAnon = classAllowAnon || action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any();
                var actionProtected = classProtected
                    || action.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any()
                    || action.GetCustomAttributes<InternalAdminAuthorizeAttribute>(inherit: true).Any();

                if (!actionProtected && !actionAllowAnon)
                {
                    unprotected.Add($"{ctrl.Name}.{action.Name}");
                }
            }
        }

        unprotected.Should().BeEmpty("every non-public business endpoint must have explicit authorization");
    }

    [Fact]
    public void Architecture_AllPriorityHardenedControllers_MustHaveGranularPermissionOnEveryAction()
    {
        var missing = new List<string>();
        foreach (var ctrl in PriorityHardenedControllers)
        {
            var classHasGranular = ctrl.GetCustomAttributes<RequirePermissionAttribute>(inherit: true).Any()
                || ctrl.GetCustomAttributes<InternalAdminAuthorizeAttribute>(inherit: true).Any();

            var actions = ctrl.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any());

            foreach (var action in actions)
            {
                if (action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any())
                    continue;

                var hasGranular = classHasGranular
                    || action.GetCustomAttributes<RequirePermissionAttribute>(inherit: true).Any()
                    || action.GetCustomAttributes<InternalAdminAuthorizeAttribute>(inherit: true).Any();

                if (!hasGranular)
                {
                    missing.Add($"{ctrl.Name}.{action.Name}");
                }
            }
        }

        missing.Should().BeEmpty("all priority hardened controllers must declare granular [RequirePermission] or [InternalAdminAuthorize] on every action");
    }

    [Fact]
    public void Architecture_InventoryFixMigration_MustNotAllowAnonymous()
    {
        var method = typeof(InventoryController).GetMethod(nameof(InventoryController.FixMigration));
        method.Should().NotBeNull();
        method!.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Should().BeEmpty();
        method.GetCustomAttributes<RequirePermissionAttribute>(inherit: true)
            .Select(a => a.PermissionCode)
            .Should().Contain(Permissions.Stock.AdjustmentCreate);
    }

    [Fact]
    public async Task CollectionController_CrossTenantQueryParam_MustReturnForbid()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"gate01_1b_coll_{Guid.NewGuid():N}")
            .Options;
        await using var db = new AppDbContext(options);
        var engine = (CollectionEngineService)RuntimeHelpers.GetUninitializedObject(typeof(CollectionEngineService));
        var ctrl = new CollectionController(db, engine);
        ctrl.ControllerContext = BuildAuthenticatedContext(tenantA, userA);

        var result = await ctrl.GetPortfolio(tenantB, null, CancellationToken.None);

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task CollectionController_CrossBranchQueryParam_MustReturnForbid()
    {
        var tenantA = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var forbiddenBranch = Guid.NewGuid();

        var branchMock = new Mock<IBranchAccessService>();
        branchMock.Setup(b => b.IsBranchAllowedAsync(tenantA, userA, forbiddenBranch, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"gate01_1b_coll_br_{Guid.NewGuid():N}")
            .Options;
        await using var db = new AppDbContext(options);
        var engine = (CollectionEngineService)RuntimeHelpers.GetUninitializedObject(typeof(CollectionEngineService));
        var ctrl = new CollectionController(db, engine);
        ctrl.ControllerContext = BuildAuthenticatedContext(tenantA, userA, branchMock.Object);

        var result = await ctrl.GetPortfolio(tenantA, forbiddenBranch, CancellationToken.None);

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task FinancialBudgetController_CrossTenantQueryParam_MustReturnForbid()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"gate01_1b_bud_{Guid.NewGuid():N}")
            .Options;
        await using var db = new AppDbContext(options);
        var budgetEngine = (OticaSaas.Application.Services.Budget.FinancialBudgetEngineService)RuntimeHelpers.GetUninitializedObject(typeof(OticaSaas.Application.Services.Budget.FinancialBudgetEngineService));
        var ctrl = new FinancialBudgetController(db, budgetEngine);
        ctrl.ControllerContext = BuildAuthenticatedContext(tenantA, userA);

        var result = await ctrl.ListCorporateBudgets(tenantB, null, CancellationToken.None);

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task TreasuryLiquidityController_CrossTenantQueryParam_MustReturnForbid()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"gate01_1b_tre_{Guid.NewGuid():N}")
            .Options;
        await using var db = new AppDbContext(options);
        var liquidityEngine = (OticaSaas.Application.Services.Treasury.TreasuryLiquidityEngineService)RuntimeHelpers.GetUninitializedObject(typeof(OticaSaas.Application.Services.Treasury.TreasuryLiquidityEngineService));
        var ctrl = new TreasuryLiquidityController(db, liquidityEngine);
        ctrl.ControllerContext = BuildAuthenticatedContext(tenantA, userA);

        var result = await ctrl.GetCorporatePosition(tenantB, CancellationToken.None);

        result.Should().BeOfType<ForbidResult>();
    }

    private static ControllerContext BuildAuthenticatedContext(Guid tenantId, Guid userId, IBranchAccessService? branchAccess = null)
    {
        var services = new ServiceCollection();
        if (branchAccess != null)
            services.AddSingleton(branchAccess);

        var claims = new[]
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("sub", userId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var httpContext = new DefaultHttpContext
        {
            User = principal,
            RequestServices = services.BuildServiceProvider()
        };
        return new ControllerContext { HttpContext = httpContext };
    }
}
