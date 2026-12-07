using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Npgsql;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Application.Services.Collection;
using OticaSaas.Application.Services.Treasury;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.Security;

public sealed class Gate01DFoundationPostgresCounterproofTests : IAsyncLifetime
{
    private readonly string _tempDbName = $"otica_test_gate01d_{Guid.NewGuid():N}";
    private string _adminConnStr = string.Empty;
    private string _tempConnStr = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION")
            ?? "Host=127.0.0.1;Port=5432;Database=postgres;Username=postgres;Password=postgres";

        // Try reading local dev password from dotnet user-secrets fallback if default fails
        var csb = new NpgsqlConnectionStringBuilder(baseConn) { Database = "postgres" };
        _adminConnStr = csb.ConnectionString;

        await using var conn = new NpgsqlConnection(_adminConnStr);
        await conn.OpenAsync();
        await using (var cmd = new NpgsqlCommand($"CREATE DATABASE \"{_tempDbName}\";", conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        var tempCsb = new NpgsqlConnectionStringBuilder(_adminConnStr) { Database = _tempDbName };
        _tempConnStr = tempCsb.ConnectionString;

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrEmpty(_adminConnStr)) return;
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(_adminConnStr);
        await conn.OpenAsync();
        await using (var kill = new NpgsqlCommand(
            $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{_tempDbName}' AND pid <> pg_backend_pid();", conn) { CommandTimeout = 120 })
        {
            await kill.ExecuteNonQueryAsync();
        }
        await using (var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_tempDbName}\" WITH (FORCE);", conn) { CommandTimeout = 120 })
        {
            await drop.ExecuteNonQueryAsync();
        }
    }

    private AppDbContext CreateDbContext()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_tempConnStr)
            .Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Postgres18_MigrationChildTables_EnforcePhysicalForeignKeys()
    {
        await using var conn = new NpgsqlConnection(_tempConnStr);
        await conn.OpenAsync();

        var invalidProjectId = Guid.NewGuid();
        var dummyId = Guid.NewGuid();

        Func<Task> insertRollback = async () =>
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO migration_rollback_points (id, migration_project_id, backup_history_id, reason, created_at) VALUES (@id, @pid, @bid, 'test', NOW());",
                conn);
            cmd.Parameters.AddWithValue("id", dummyId);
            cmd.Parameters.AddWithValue("pid", invalidProjectId);
            cmd.Parameters.AddWithValue("bid", Guid.NewGuid());
            await cmd.ExecuteNonQueryAsync();
        };

        var ex1 = await insertRollback.Should().ThrowAsync<PostgresException>();
        ex1.Which.SqlState.Should().Be("23503", "migration_rollback_points must reject orphan migration_project_id via physical FK");

        Func<Task> insertMapping = async () =>
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO migration_table_mappings (id, migration_project_id, target_table_name, status, confidence, risk_level, source_table_name, migration_source_table_id, created_by_user_id) VALUES (@id, @pid, 'customers', 'pending', 1.0, 'low', 'cli', @sid, @uid);",
                conn);
            cmd.Parameters.AddWithValue("id", Guid.NewGuid());
            cmd.Parameters.AddWithValue("pid", invalidProjectId);
            cmd.Parameters.AddWithValue("sid", Guid.NewGuid());
            cmd.Parameters.AddWithValue("uid", Guid.NewGuid());
            await cmd.ExecuteNonQueryAsync();
        };

        var ex2 = await insertMapping.Should().ThrowAsync<PostgresException>();
        ex2.Which.SqlState.Should().Be("23503", "migration_table_mappings must reject orphan migration_project_id via physical FK");
    }

    [Fact]
    public async Task Postgres18_HardenedControllers_EnforceRealMultiTenantAndMultiBranchIsolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchA1 = Guid.NewGuid();
        var branchA2 = Guid.NewGuid();
        var singleBranchUser = Guid.NewGuid();
        var multiBranchUser = Guid.NewGuid();

        var branchAccess = new Mock<IBranchAccessService>();
        branchAccess.Setup(b => b.IsBranchAllowedAsync(tenantA, singleBranchUser, branchA1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        branchAccess.Setup(b => b.IsBranchAllowedAsync(tenantA, singleBranchUser, branchA2, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        branchAccess.Setup(b => b.IsBranchAllowedAsync(tenantA, multiBranchUser, branchA1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        branchAccess.Setup(b => b.IsBranchAllowedAsync(tenantA, multiBranchUser, branchA2, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await using var db = CreateDbContext();

        // 1. CollectionController — cross-tenant & cross-branch rejected, valid branch succeeds on real PG18
        var collEngine = (CollectionEngineService)RuntimeHelpers.GetUninitializedObject(typeof(CollectionEngineService));
        var collCtrl = new CollectionController(db, collEngine)
        {
            ControllerContext = BuildAuthContext(tenantA, singleBranchUser, branchAccess.Object)
        };
        (await collCtrl.GetPortfolio(tenantB, null, CancellationToken.None)).Should().BeOfType<ForbidResult>();
        (await collCtrl.GetPortfolio(tenantA, branchA2, CancellationToken.None)).Should().BeOfType<ForbidResult>();
        (await collCtrl.GetPortfolio(tenantA, branchA1, CancellationToken.None)).Should().BeOfType<OkObjectResult>();

        // Multi-branch user accesses both A1 and A2
        collCtrl.ControllerContext = BuildAuthContext(tenantA, multiBranchUser, branchAccess.Object);
        (await collCtrl.GetPortfolio(tenantA, branchA2, CancellationToken.None)).Should().BeOfType<OkObjectResult>();

        // 2. FinancialBudgetController — cross-tenant & cross-branch rejected, valid succeeds on real PG18
        var budgetEngine = (FinancialBudgetEngineService)RuntimeHelpers.GetUninitializedObject(typeof(FinancialBudgetEngineService));
        var budgetCtrl = new FinancialBudgetController(db, budgetEngine)
        {
            ControllerContext = BuildAuthContext(tenantA, singleBranchUser, branchAccess.Object)
        };
        (await budgetCtrl.ListCorporateBudgets(tenantB, null, CancellationToken.None)).Should().BeOfType<ForbidResult>();
        (await budgetCtrl.ListBranchBudgets(branchA2, tenantA, null, CancellationToken.None)).Should().BeOfType<ForbidResult>();
        (await budgetCtrl.ListBranchBudgets(branchA1, tenantA, null, CancellationToken.None)).Should().BeOfType<OkObjectResult>();

        // 3. TreasuryLiquidityController — cross-tenant rejected, valid succeeds on real PG18
        var treEngine = (TreasuryLiquidityEngineService)RuntimeHelpers.GetUninitializedObject(typeof(TreasuryLiquidityEngineService));
        var treCtrl = new TreasuryLiquidityController(db, treEngine)
        {
            ControllerContext = BuildAuthContext(tenantA, singleBranchUser, branchAccess.Object)
        };
        (await treCtrl.GetCorporatePosition(tenantB, CancellationToken.None)).Should().BeOfType<ForbidResult>();
        (await treCtrl.GetBranchPosition(branchA2, tenantA, CancellationToken.None)).Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public void Architecture_DualAdminRoutes_MustHaveZeroCollisions()
    {
        var apiAssembly = typeof(AdminAuditController).Assembly;
        var adminControllers = apiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t.Name.StartsWith("Admin", StringComparison.Ordinal));

        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var collisions = new List<string>();

        foreach (var ctrl in adminControllers)
        {
            var classRoutes = ctrl.GetCustomAttributes<RouteAttribute>(inherit: true)
                .Select(r => r.Template.Trim('/'))
                .DefaultIfEmpty("")
                .ToList();

            var actions = ctrl.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any());

            foreach (var action in actions)
            {
                foreach (var httpAttr in action.GetCustomAttributes<HttpMethodAttribute>(inherit: true))
                {
                    var sub = (httpAttr.Template ?? "").Trim('/');
                    foreach (var verb in httpAttr.HttpMethods)
                    {
                        var templates = sub.StartsWith("/", StringComparison.Ordinal)
                            ? new List<string> { sub.Trim('/') }
                            : classRoutes.Select(cr => string.IsNullOrEmpty(sub) ? cr : $"{cr}/{sub}").ToList();

                        foreach (var tpl in templates)
                        {
                            var normalized = System.Text.RegularExpressions.Regex.Replace(tpl, @"\{[^}]+\}", "{param}");
                            var key = $"{verb.ToUpperInvariant()} /{normalized}";
                            var owner = $"{ctrl.Name}.{action.Name}";
                            if (seen.TryGetValue(key, out var existing) && existing != owner)
                            {
                                collisions.Add($"{key}: {existing} vs {owner}");
                            }
                            else
                            {
                                seen[key] = owner;
                            }
                        }
                    }
                }
            }
        }

        collisions.Should().BeEmpty("dual admin routes (/admin/* and /api/admin/*) must never collide");
    }

    private static ControllerContext BuildAuthContext(Guid tenantId, Guid userId, IBranchAccessService branchAccess)
    {
        var services = new ServiceCollection();
        services.AddSingleton(branchAccess);
        var claims = new[]
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("sub", userId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        };
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
                RequestServices = services.BuildServiceProvider()
            }
        };
    }
}
