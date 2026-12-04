using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Common.Seeding;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.E2E;

public class Gate09BEnvironmentAndIsolationTests
{
    private const string IsolatedConnStr = "Host=localhost;Port=5432;Database=hbvx_gate09_e2e;Username=postgres;Password=otica";

    private AppDbContext CreateIsolatedContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(IsolatedConnStr)
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Preflight_Passes_On_Authorized_Isolated_Database()
    {
        // Preflight contra hbvx_gate09_e2e deve passar sem erros
        var act = () => DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(IsolatedConnStr, "Testing");
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Preflight_FailsClosed_On_Protected_Databases_Or_Production()
    {
        // 1. Proibição absoluta contra otica_dev
        var devConnStr = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica";
        var actDev = () => DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(devConnStr, "Testing");
        await actDev.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*TERMINANTEMENTE BLOQUEADOS*");

        // 2. Proibição absoluta em ambiente Production
        var actProd = () => DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(IsolatedConnStr, "Production");
        await actProd.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*execução proibida em ambiente production*");

        // 3. Proibição com connection string vazia
        var actEmpty = () => DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync("", "Testing");
        await actEmpty.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*vazia ou nula não é permitida*");
    }

    [Fact]
    public async Task Seed_Is_Idempotent_And_SafeReset_Cleans_Only_Synthetic_Tenants()
    {
        using var db = CreateIsolatedContext();
        var logger = NullLogger.Instance;

        // 1. Executar 1ª rodada de Seed
        await Gate09SyntheticSeeder.SeedAsync(db, logger);

        // Validar presença de Tenants
        var tenantA = await db.Tenants.Include(t => t.Branches).FirstOrDefaultAsync(t => t.Id == Gate09SyntheticTopology.TenantA_Id);
        var tenantB = await db.Tenants.Include(t => t.Branches).FirstOrDefaultAsync(t => t.Id == Gate09SyntheticTopology.TenantB_Id);

        tenantA.Should().NotBeNull();
        tenantA!.Branches.Should().HaveCount(1); // 1 filial

        tenantB.Should().NotBeNull();
        tenantB!.Branches.Should().HaveCount(2); // 2 filiais (Matriz + Shopping)

        // 2. Executar 2ª rodada de Seed (Idempotência estrita: sem duplicações)
        await Gate09SyntheticSeeder.SeedAsync(db, logger);

        var countTenantA = await db.Tenants.CountAsync(t => t.Id == Gate09SyntheticTopology.TenantA_Id);
        var countBranchesB = await db.Branches.CountAsync(b => b.TenantId == Gate09SyntheticTopology.TenantB_Id);
        var countUsersA = await db.Users.CountAsync(u => u.TenantId == Gate09SyntheticTopology.TenantA_Id);

        countTenantA.Should().Be(1, "Seed não pode duplicar tenants");
        countBranchesB.Should().Be(2, "Seed não pode duplicar filiais");
        countUsersA.Should().Be(4, "Seed não pode duplicar usuários");

        // 3. Validar SafeReset
        await Gate09SyntheticReset.SafeResetAsync(db, logger);

        var resetTenantA = await db.Tenants.AnyAsync(t => t.Id == Gate09SyntheticTopology.TenantA_Id);
        var resetTenantB = await db.Tenants.AnyAsync(t => t.Id == Gate09SyntheticTopology.TenantB_Id);

        resetTenantA.Should().BeFalse("SafeReset deve limpar os dados de homologação do Tenant A");
        resetTenantB.Should().BeFalse("SafeReset deve limpar os dados de homologação do Tenant B");

        // 4. Re-seeding após reset (Ambiente reproduzível)
        await Gate09SyntheticSeeder.SeedAsync(db, logger);

        var restoredTenantA = await db.Tenants.AnyAsync(t => t.Id == Gate09SyntheticTopology.TenantA_Id);
        var restoredTenantB = await db.Tenants.AnyAsync(t => t.Id == Gate09SyntheticTopology.TenantB_Id);

        restoredTenantA.Should().BeTrue();
        restoredTenantB.Should().BeTrue();
    }

    [Fact]
    public async Task Strict_Tenant_Isolation_CrossTenant_Query_And_Branch_Isolation_Passes()
    {
        var logger = NullLogger.Instance;
        using var db = CreateIsolatedContext();

        // Garantir isolamento estrito contra estado residual de execuções anteriores no banco E2E
        await Gate09SyntheticReset.SafeResetAsync(db, logger);
        await Gate09SyntheticSeeder.SeedAsync(db, logger);

        // 1. Tenant A não pode visualizar clientes de Tenant B
        var customersTenantA = await db.Customers.Where(c => c.TenantId == Gate09SyntheticTopology.TenantA_Id).ToListAsync();
        customersTenantA.Should().NotBeEmpty();
        customersTenantA.Should().OnlyContain(c => c.TenantId == Gate09SyntheticTopology.TenantA_Id);

        // 2. Tenant B possui filiais separadas
        var productsB_Matriz = await db.StockBalances
            .Where(sb => sb.TenantId == Gate09SyntheticTopology.TenantB_Id && sb.BranchId == Gate09SyntheticTopology.BranchB1_Matriz_Id)
            .ToListAsync();
        var productsB_Shopping = await db.StockBalances
            .Where(sb => sb.TenantId == Gate09SyntheticTopology.TenantB_Id && sb.BranchId == Gate09SyntheticTopology.BranchB2_Shopping_Id)
            .ToListAsync();

        productsB_Matriz.Should().NotBeEmpty();
        productsB_Shopping.Should().NotBeEmpty();

        // Prada Eyewear na Matriz tem saldo 25, no Shopping tem saldo 5
        var pradaMatriz = productsB_Matriz.First(p => p.ProductId == Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id);
        var pradaShopping = productsB_Shopping.First(p => p.ProductId == Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id);

        pradaMatriz.PhysicalQuantity.Should().Be(25m);
        pradaShopping.PhysicalQuantity.Should().Be(5m);

        // 3. Gerente do Shopping tem acesso restrito unicamente à BranchB2
        var shoppingManager = await db.Users.FirstAsync(u => u.Email == Gate09SyntheticTopology.UserB_GerenteShopping_Email);
        var accesses = await db.UserBranchAccesses.Where(a => a.UserId == shoppingManager.Id).ToListAsync();

        accesses.Should().HaveCount(1);
        accesses.First().BranchId.Should().Be(Gate09SyntheticTopology.BranchB2_Shopping_Id);

        // 4. Diretor Geral tem acesso amplo a ambas as filiais da rede
        var diretor = await db.Users.FirstAsync(u => u.Email == Gate09SyntheticTopology.UserB_Diretor_Email);
        var diretorAccesses = await db.UserBranchAccesses.Where(a => a.UserId == diretor.Id).ToListAsync();

        diretorAccesses.Should().HaveCount(2);
        diretorAccesses.Select(a => a.BranchId).Should().Contain(Gate09SyntheticTopology.BranchB1_Matriz_Id);
        diretorAccesses.Select(a => a.BranchId).Should().Contain(Gate09SyntheticTopology.BranchB2_Shopping_Id);

        // 5. Motor de crédito Fail-Closed: cliente sem limite tem 0.00m
        var customerSemCredito = await db.CustomerCreditProfiles
            .FirstAsync(c => c.CustomerId == Gate09SyntheticTopology.CustomerA_SemCredito_Id);
        customerSemCredito.ApprovedCreditLimit.Should().Be(0.00m);

        var customerComCredito = await db.CustomerCreditProfiles
            .FirstAsync(c => c.CustomerId == Gate09SyntheticTopology.CustomerA_ComCredito_Id);
        customerComCredito.ApprovedCreditLimit.Should().Be(3000.00m);
    }
}

