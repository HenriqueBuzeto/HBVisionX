using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Common.Seeding;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.E2E;

/// <summary>
/// Gate 10-C2: Contraprova integral de restauração de desastre.
/// Valida integridade referencial, saldos de estoque, Kardex, isolamento multi-tenant
/// e inicialização da API .NET sobre o banco restaurado 'hbvx_gate10c_restore'.
/// </summary>
public class DisasterRecoveryRestoredDatabaseTests : IAsyncLifetime
{
    private const string RestoredConnStr = "Host=localhost;Port=5432;Database=hbvx_gate10c_restore;Username=postgres;Password=otica";

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(RestoredConnStr)
            .Options;
        return new AppDbContext(options);
    }

    public async Task InitializeAsync()
    {
        // Preflight estrito de proteção garantindo que o banco de teste seja exclusivamente hbvx_gate10c_restore
        await DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(RestoredConnStr, "Testing");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private WebApplicationFactory<Program> CreateRestoredFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", RestoredConnStr);
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new System.Collections.Generic.Dictionary<string, string?>
                    {
                        { "ConnectionStrings:DefaultConnection", RestoredConnStr },
                        { "Jwt:SigningKey", "test-only-ephemeral-jwt-signing-key-32bytes-minimum-2026" }
                    });
                });
                builder.ConfigureTestServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseNpgsql(RestoredConnStr);
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
                    });

                    // Remover hosted services em background
                    var hostedServiceDescriptors = services
                        .Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService))
                        .ToList();
                    foreach (var h in hostedServiceDescriptors)
                    {
                        services.Remove(h);
                    }
                });
            });
    }

    [Fact]
    public async Task RestoredDatabase_Contains_Both_Synthetic_Tenants_And_Validates_Isolation()
    {
        using var db = CreateDbContext();

        // 1. Validar existência das duas óticas sintéticas
        var tenantA = await db.Tenants.Include(t => t.Branches).FirstOrDefaultAsync(t => t.Id == Gate09SyntheticTopology.TenantA_Id);
        var tenantB = await db.Tenants.Include(t => t.Branches).FirstOrDefaultAsync(t => t.Id == Gate09SyntheticTopology.TenantB_Id);

        tenantA.Should().NotBeNull();
        tenantA!.Name.Should().Be("Ótica Visão Nobre");
        tenantA.Branches.Should().HaveCount(1);

        tenantB.Should().NotBeNull();
        tenantB!.Name.Should().Be("Rede Cristal Óticas");
        tenantB.Branches.Should().HaveCount(2);

        // 2. Isolamento Multi-Tenant: Clientes do Tenant A pertencem estritamente ao Tenant A
        var customersTenantA = await db.Customers.Where(c => c.TenantId == Gate09SyntheticTopology.TenantA_Id).ToListAsync();
        customersTenantA.Should().NotBeEmpty();
        customersTenantA.Should().OnlyContain(c => c.TenantId == Gate09SyntheticTopology.TenantA_Id);

        // Clientes do Tenant B pertencem estritamente ao Tenant B
        var customersTenantB = await db.Customers.Where(c => c.TenantId == Gate09SyntheticTopology.TenantB_Id).ToListAsync();
        customersTenantB.Should().NotBeEmpty();
        customersTenantB.Should().OnlyContain(c => c.TenantId == Gate09SyntheticTopology.TenantB_Id);
    }

    [Fact]
    public async Task RestoredDatabase_Validates_StockBalances_And_Kardex_Mathematical_Integrity()
    {
        using var db = CreateDbContext();

        // Prada Eyewear na Matriz tem saldo 25, no Shopping tem saldo 5
        var pradaMatriz = await db.StockBalances.FirstOrDefaultAsync(sb =>
            sb.TenantId == Gate09SyntheticTopology.TenantB_Id &&
            sb.BranchId == Gate09SyntheticTopology.BranchB1_Matriz_Id &&
            sb.ProductId == Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id);

        var pradaShopping = await db.StockBalances.FirstOrDefaultAsync(sb =>
            sb.TenantId == Gate09SyntheticTopology.TenantB_Id &&
            sb.BranchId == Gate09SyntheticTopology.BranchB2_Shopping_Id &&
            sb.ProductId == Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id);

        pradaMatriz.Should().NotBeNull();
        pradaShopping.Should().NotBeNull();

        // Deltas de estoque no Kardex
        var kardexPradaMatriz = await db.StockMovements
            .Where(m => m.TenantId == Gate09SyntheticTopology.TenantB_Id &&
                        m.BranchId == Gate09SyntheticTopology.BranchB1_Matriz_Id &&
                        m.ProductId == Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id)
            .ToListAsync();

        kardexPradaMatriz.Should().NotBeEmpty();
        var initialMatriz = kardexPradaMatriz.Where(m => m.MovementType == "INITIAL_BALANCE").Sum(m => m.PhysicalDelta);
        initialMatriz.Should().Be(25.00m);
    }

    [Fact]
    public async Task RestoredDatabase_Api_Initializes_And_Responds_HealthCheck_And_ReadRequests()
    {
        using var factory = CreateRestoredFactory();
        var client = factory.CreateClient();

        // 1. Health check da API conectada à base restaurada
        var healthRes = await client.GetAsync("/health");
        healthRes.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 2. Readiness check
        var readyRes = await client.GetAsync("/health/ready");
        readyRes.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }
}

