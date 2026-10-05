using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class EnterprisePermissionEngineTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    #region Catalog & Seed Validation Tests

    [Fact]
    public void PermissionCatalog_HasExactly153CanonicalPermissions()
    {
        var count = PermissionCatalogSeed.AllPermissions.Length;
        Assert.Equal(153, count);
    }

    [Fact]
    public void PermissionCatalog_AllKeysFollowStrictCanonicalPattern()
    {
        var regex = new Regex(@"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$", RegexOptions.Compiled);

        foreach (var p in PermissionCatalogSeed.AllPermissions)
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Code), $"PermissionCode empty in {p.DisplayName}");
            Assert.DoesNotContain(" ", p.Code);
            Assert.DoesNotContain("\\", p.Code);
            Assert.DoesNotContain("/", p.Code);
            Assert.Matches(regex, p.Code);
        }
    }

    [Fact]
    public void PermissionCatalog_ZeroDuplicates()
    {
        var duplicates = PermissionCatalogSeed.AllPermissions
            .GroupBy(p => p.Code, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(duplicates);
    }

    [Fact]
    public void PermissionCatalog_SpecificEscapeCases_HaveNoBackslashes()
    {
        // Validação específica solicitada pelo gate
        var codes = PermissionCatalogSeed.AllPermissions.Select(p => p.Code).ToHashSet();

        Assert.Contains("cash.withdraw.create", codes);
        Assert.DoesNotContain("cash.withdraw\\.create", codes);

        Assert.Contains("finance.cashflow.view", codes);
        Assert.DoesNotContain("finance.cashflow\\.view", codes);

        Assert.Contains("dashboard.chart.cash_flow.view", codes);
        Assert.DoesNotContain("dashboard.chart.cash_flow\\.view", codes);
    }

    [Fact]
    public void PermissionCatalog_AllDependencies_PointToExistingKeys()
    {
        var allKeys = PermissionCatalogSeed.AllPermissions.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var p in PermissionCatalogSeed.AllPermissions)
        {
            if (!string.IsNullOrWhiteSpace(p.Dependencies))
            {
                var deps = p.Dependencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var dep in deps)
                {
                    Assert.Contains(dep, allKeys);
                }
            }
        }
    }

    [Fact]
    public void PermissionsConstants_MatchCatalog_OneToOne()
    {
        var catalogKeys = PermissionCatalogSeed.AllPermissions.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var constantType = typeof(Permissions);
        var nestedTypes = constantType.GetNestedTypes(BindingFlags.Public | BindingFlags.Static);

        var extractedConstants = nestedTypes
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetValue(null)!)
            .ToList();

        Assert.Equal(153, extractedConstants.Count);

        foreach (var constant in extractedConstants)
        {
            Assert.Contains(constant, catalogKeys);
        }
    }

    [Fact]
    public async Task PermissionCatalogSeed_IsIdempotent_WhenExecutedConsecutively()
    {
        using var db = CreateInMemoryDbContext();
        var logger = NullLogger.Instance;

        // 1ª Execução
        await PermissionCatalogSeed.SeedPermissionsAsync(db, logger);
        var countFirst = await db.Permissions.CountAsync();
        Assert.Equal(153, countFirst);

        // 2ª Execução consecutiva
        await PermissionCatalogSeed.SeedPermissionsAsync(db, logger);
        var countSecond = await db.Permissions.CountAsync();
        Assert.Equal(153, countSecond);
    }

    #endregion

    #region Precedence & Isolation Tests

    [Fact]
    public async Task TenantDirector_AlwaysReceives_Allow_WithinOwnTenant()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var directorId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = directorId,
            TenantId = tenantId,
            Name = "Diretor Executivo",
            Email = "diretor@tenant.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = true,
            AuthRevision = 1
        });
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var decision = await engine.EvaluateAsync(tenantId, directorId, Permissions.Sales.Cancel, EnforcementMode.Enforced);

        Assert.True(decision.Allowed);
        Assert.Equal("TenantDirector", decision.Source);
    }

    [Fact]
    public async Task TenantDirector_Fails_WhenAccessingCrossTenant()
    {
        using var db = CreateInMemoryDbContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var directorId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = directorId,
            TenantId = tenantA,
            Name = "Diretor Tenant A",
            Email = "diretor@tenantA.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = true,
            AuthRevision = 1
        });
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        // Tentativa de acessar Tenant B
        var decision = await engine.EvaluateAsync(tenantB, directorId, Permissions.Sales.Cancel, EnforcementMode.Enforced);

        Assert.False(decision.Allowed);
        Assert.Equal("deny", decision.Mode);
    }

    [Fact]
    public async Task UserDeny_Overrides_GroupAllow()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "João Gerente",
            Email = "joao@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(user);

        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Sales.Cancel,
            DisplayName = "Cancelar Venda",
            Module = "Sales",
            Resource = "Pos",
            Action = "Cancel",
            RiskLevel = "CRITICAL",
            IsActive = true
        };
        db.Permissions.Add(permission);

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Gerente",
            Status = "active",
            GroupRevision = 1
        };
        db.Profiles.Add(profile);

        db.ProfilePermissions.Add(new ProfilePermission
        {
            TenantId = tenantId,
            ProfileId = profile.Id,
            PermissionId = permission.Id,
            AccessMode = "allow"
        });

        db.UserProfiles.Add(new UserProfile
        {
            TenantId = tenantId,
            UserId = userId,
            ProfileId = profile.Id
        });

        // Override explícito DENY
        db.UserPermissionOverrides.Add(new UserPermissionOverride
        {
            TenantId = tenantId,
            UserId = userId,
            PermissionId = permission.Id,
            AccessMode = "deny",
            Reason = "Bloqueio preventivo de cancelamento para João"
        });

        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var decision = await engine.EvaluateAsync(tenantId, userId, Permissions.Sales.Cancel, EnforcementMode.Enforced);

        Assert.False(decision.Allowed);
        Assert.Equal("UserOverrideDENY", decision.Source);
    }

    [Fact]
    public async Task UserAllow_GrantsPermission_WithoutGroupAssociation()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Maria Vendedora",
            Email = "maria@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(user);

        var permSettle = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Finance.ReceivablesSettle,
            DisplayName = "Baixar Titulo",
            Module = "Finance",
            Resource = "Receivables",
            Action = "Settle",
            RiskLevel = "MEDIUM",
            IsActive = true
        };
        var permDre = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Finance.DreView,
            DisplayName = "Ver DRE",
            Module = "Finance",
            Resource = "DRE",
            Action = "View",
            RiskLevel = "CRITICAL",
            IsActive = true
        };
        db.Permissions.AddRange(permSettle, permDre);

        // Maria ganha override ALLOW para receivables.settle
        db.UserPermissionOverrides.Add(new UserPermissionOverride
        {
            TenantId = tenantId,
            UserId = userId,
            PermissionId = permSettle.Id,
            AccessMode = "allow",
            Reason = "Autorizada pontualmente a receber parcelas"
        });

        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var settleDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Finance.ReceivablesSettle, EnforcementMode.Enforced);
        var dreDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Finance.DreView, EnforcementMode.Enforced);

        Assert.True(settleDecision.Allowed);
        Assert.Equal("UserOverrideALLOW", settleDecision.Source);

        Assert.False(dreDecision.Allowed);
        Assert.Equal("DefaultDENY", dreDecision.Source);
    }

    [Fact]
    public async Task MultipleGroups_UnionOfPermissions_IsGranted()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Carlos Multi-Função",
            Email = "carlos@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(user);

        var permSales = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.View, DisplayName = "Vendas", Module = "Sales", Resource = "Pos", Action = "View", RiskLevel = "LOW", IsActive = true };
        var permStock = new Permission { Id = Guid.NewGuid(), Code = Permissions.Stock.View, DisplayName = "Estoque", Module = "Stock", Resource = "Inventory", Action = "View", RiskLevel = "LOW", IsActive = true };
        db.Permissions.AddRange(permSales, permStock);

        var profileSales = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Vendedor", Status = "active" };
        var profileStock = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Estoque", Status = "active" };
        db.Profiles.AddRange(profileSales, profileStock);

        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileSales.Id, PermissionId = permSales.Id, AccessMode = "allow" });
        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileStock.Id, PermissionId = permStock.Id, AccessMode = "allow" });

        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = userId, ProfileId = profileSales.Id });
        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = userId, ProfileId = profileStock.Id });

        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var salesDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Sales.View, EnforcementMode.Enforced);
        var stockDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Stock.View, EnforcementMode.Enforced);

        Assert.True(salesDecision.Allowed);
        Assert.True(stockDecision.Allowed);
    }

    [Fact]
    public async Task InactiveUser_Or_InactivePermission_AlwaysReturnsDeny()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Inativo",
            Email = "inativo@empresa.com",
            PasswordHash = "hash",
            Status = "inactive",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(user);

        var perm = new Permission { Id = Guid.NewGuid(), Code = Permissions.Dashboard.View, DisplayName = "Dash", Module = "Dashboard", Resource = "Overview", Action = "View", RiskLevel = "LOW", IsActive = false };
        db.Permissions.Add(perm);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var decision = await engine.EvaluateAsync(tenantId, userId, Permissions.Dashboard.View, EnforcementMode.Enforced);
        Assert.False(decision.Allowed);
    }

    #endregion

    #region Shadow Mode & Cache Revision Tests

    [Fact]
    public async Task ShadowMode_AllowsExecution_AndMarksWouldDeny()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Operador Sem Permissao",
            Email = "operador@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(user);

        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Stock.InventoryApprove,
            DisplayName = "Aprovar Inventario",
            Module = "Stock",
            Resource = "Count",
            Action = "Approve",
            RiskLevel = "CRITICAL",
            IsActive = true
        };
        db.Permissions.Add(permission);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        // Avaliação em Shadow Mode
        var shadowDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Stock.InventoryApprove, EnforcementMode.Shadow);

        Assert.True(shadowDecision.Allowed);
        Assert.True(shadowDecision.ShadowModeWouldDeny);
        Assert.Equal("shadow_allowed", shadowDecision.Mode);

        // Mesma avaliação em Enforced Mode
        var enforcedDecision = await engine.EvaluateAsync(tenantId, userId, Permissions.Stock.InventoryApprove, EnforcementMode.Enforced);
        Assert.False(enforcedDecision.Allowed);
        Assert.Equal("deny", enforcedDecision.Mode);
    }

    #endregion

    #region Management Ceiling & Legacy Alias Tests

    [Fact]
    public async Task ManagementCeiling_PreventsDemoting_SoleDirector()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var directorId = Guid.NewGuid();
        var anotherAdminId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = directorId,
            TenantId = tenantId,
            Name = "Único Diretor",
            Email = "diretor@tenant.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = true
        });

        db.Users.Add(new User
        {
            Id = anotherAdminId,
            TenantId = tenantId,
            Name = "Outro Diretor",
            Email = "diretor2@tenant.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = true
        });

        await db.SaveChangesAsync();

        var guard = new ManagementCeilingGuard(db);

        // Tentativa do diretor remover o próprio status
        var (selfDemoteAllowed, selfReason) = await guard.CanDemoteDirectorAsync(tenantId, directorId, directorId);
        Assert.False(selfDemoteAllowed);
        Assert.Contains("próprio status", selfReason);

        // Um diretor demitindo o outro quando há 2 -> permitido
        var (allowedWithTwo, _) = await guard.CanDemoteDirectorAsync(tenantId, directorId, anotherAdminId);
        Assert.True(allowedWithTwo);

        // Se removermos o segundo diretor e sobrar apenas 1
        db.Users.Remove(db.Users.First(u => u.Id == anotherAdminId));
        await db.SaveChangesAsync();

        var (allowedWithOne, reasonWithOne) = await guard.CanDemoteDirectorAsync(tenantId, directorId, anotherAdminId);
        Assert.False(allowedWithOne);
        Assert.Contains("sem nenhum Diretor", reasonWithOne);
    }

    [Fact]
    public async Task TenantWithoutDirector_DoesNotPromoteOperator_AndEvaluatesNormally()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var operatorId = Guid.NewGuid();

        // Operador comum criado em um tenant que não possui nenhum diretor
        var opUser = new User
        {
            Id = operatorId,
            TenantId = tenantId,
            Name = "Operador Normal",
            Email = "op@tenant.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            AuthRevision = 1
        };
        db.Users.Add(opUser);

        var perm = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Sales.Create,
            DisplayName = "Criar Venda",
            Module = "Sales",
            Resource = "Pos",
            Action = "Create",
            RiskLevel = "LOW",
            IsActive = true
        };
        db.Permissions.Add(perm);

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Vendedor",
            Status = "active",
            GroupRevision = 1
        };
        db.Profiles.Add(profile);

        db.ProfilePermissions.Add(new ProfilePermission
        {
            TenantId = tenantId,
            ProfileId = profile.Id,
            PermissionId = perm.Id,
            AccessMode = "allow"
        });

        db.UserProfiles.Add(new UserProfile
        {
            TenantId = tenantId,
            UserId = operatorId,
            ProfileId = profile.Id
        });

        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        // 1. Avaliar permissão concedida pelo Grupo (Sales.Create)
        var allowedDecision = await engine.EvaluateAsync(tenantId, operatorId, Permissions.Sales.Create, EnforcementMode.Enforced);
        Assert.True(allowedDecision.Allowed);
        Assert.Equal("allow", allowedDecision.Mode);

        // 2. Comprovar que o operador NÃO virou Diretor no banco (0 auto-elevação)
        var refreshedUser = await db.Users.AsNoTracking().FirstAsync(u => u.Id == operatorId);
        Assert.False(refreshedUser.IsTenantDirector);

        // 3. Avaliar permissão crítica NÃO concedida (Sales.Cancel) -> deve ser DENY, nunca ALLOW de diretor
        var deniedDecision = await engine.EvaluateAsync(tenantId, operatorId, Permissions.Sales.Cancel, EnforcementMode.Enforced);
        Assert.False(deniedDecision.Allowed);
        Assert.Equal("deny", deniedDecision.Mode);
    }

    [Fact]
    public void LegacyPermissionAliases_NormalizesCorrectly()
    {
        Assert.Equal("customers.view", LegacyPermissionAliases.Normalize("customer.view"));
        Assert.Equal("quotes.create", LegacyPermissionAliases.Normalize("comercial.orcamentos.criar"));
        Assert.Equal("returns.process", LegacyPermissionAliases.Normalize("comercial.devolucoes.processar"));
        Assert.Equal("stock.inventory.approve", LegacyPermissionAliases.Normalize("estoque.inventario.aprovar"));
        Assert.Equal("finance.dre.view", LegacyPermissionAliases.Normalize("financeiro.dre.visualizar"));
        Assert.Equal("finance.cashflow.view", LegacyPermissionAliases.Normalize("financeiro.fluxo.visualizar"));
    }

    #endregion
}
