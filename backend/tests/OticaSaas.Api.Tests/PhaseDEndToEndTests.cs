using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Policies;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class PhaseDEndToEndTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"PhaseD_TestDb_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task E2E_Vendedor_CanPerformSales_CannotAccessDRE_GainsReceivablesOnOverride()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        // 1. Criar Vendedor e Filial
        var seller = new User
        {
            Id = sellerId,
            TenantId = tenantId,
            Name = "Carlos Vendedor",
            Email = "carlos@otica.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            PrimaryBranchId = branchId,
            AuthRevision = 1
        };
        db.Users.Add(seller);

        var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Filial Matriz" };
        db.Branches.Add(branch);

        // 2. Permissões Canônicas
        var permSalesView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.View, DisplayName = "Ver Vendas", Module = "Sales", IsActive = true };
        var permSalesCreate = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.Create, DisplayName = "Criar Venda", Module = "Sales", IsActive = true };
        var permSalesCancel = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.Cancel, DisplayName = "Cancelar Venda", Module = "Sales", RiskLevel = "CRITICAL", IsActive = true };
        var permDreView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Finance.DreView, DisplayName = "Ver DRE", Module = "Finance", RiskLevel = "CRITICAL", IsActive = true };
        var permReceivablesSettle = new Permission { Id = Guid.NewGuid(), Code = Permissions.Finance.ReceivablesSettle, DisplayName = "Baixar Recebível", Module = "Finance", IsActive = true };

        db.Permissions.AddRange(permSalesView, permSalesCreate, permSalesCancel, permDreView, permReceivablesSettle);

        // 3. Grupo Vendedor concede apenas sales.view e sales.create
        var profileSeller = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Vendedor Padrão", Status = "active", HierarchyLevel = 10 };
        db.Profiles.Add(profileSeller);

        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileSeller.Id, PermissionId = permSalesView.Id, AccessMode = "allow" });
        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileSeller.Id, PermissionId = permSalesCreate.Id, AccessMode = "allow" });

        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = sellerId, ProfileId = profileSeller.Id });
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var permissionEngine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);
        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);
        var branchAccess = new BranchAccessService(db);

        // 4. Testar Endpoint Operacional /auth/me/effective-access
        var controller = new AuthEffectiveAccessController(db, policyEngine, branchAccess);
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", sellerId.ToString()),
            new Claim("tenant_id", tenantId.ToString())
        }, "TestAuth"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var actionResult = await controller.GetMyEffectiveAccess(default);
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var effectiveData = (EffectiveAccessResponse)okResult.Value!.GetType().GetProperty("data")!.GetValue(okResult.Value)!;

        // Vendedor PODE: sales.view e sales.create
        Assert.True(effectiveData.Permissions[Permissions.Sales.View]);
        Assert.True(effectiveData.Permissions[Permissions.Sales.Create]);

        // Vendedor NÃO PODE: sales.cancel e finance.dre.view
        Assert.False(effectiveData.Permissions[Permissions.Sales.Cancel]);
        Assert.False(effectiveData.Permissions[Permissions.Finance.DreView]);
        Assert.False(effectiveData.Permissions[Permissions.Finance.ReceivablesSettle]);

        // 5. Adicionar Override Individual: finance.receivables.settle (ALLOW)
        var userSecurityController = new EnterpriseAdminUserSecurityController(db, permissionEngine, new ManagementCeilingGuard(db));
        userSecurityController.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Simula Diretor aplicando o override
        db.Users.Add(new User { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), TenantId = tenantId, Name = "Diretor", Email = "dir@otica.com", PasswordHash = "h", IsTenantDirector = true });
        await db.SaveChangesAsync();

        var directorContext = new DefaultHttpContext();
        directorContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "11111111-1111-1111-1111-111111111111"),
            new Claim("tenant_id", tenantId.ToString())
        }, "TestAuth"));
        userSecurityController.ControllerContext = new ControllerContext { HttpContext = directorContext };

        await userSecurityController.SetUserOverride(sellerId, new SetUserOverrideCommand(
            PermissionCode: Permissions.Finance.ReceivablesSettle,
            AccessMode: "allow",
            LimitValue: null,
            LimitPayload: null,
            Reason: "Autorizado a receber no balcão"
        ), default);

        // 6. Reavaliar Effective Access do Vendedor pós-override
        var actionResult2 = await controller.GetMyEffectiveAccess(default);
        var okResult2 = Assert.IsType<OkObjectResult>(actionResult2);
        var effectiveData2 = (EffectiveAccessResponse)okResult2.Value!.GetType().GetProperty("data")!.GetValue(okResult2.Value)!;

        // Agora Vendedor PODE baixar recebíveis, mas CONTINUA SEM DRE ou cancelamento
        Assert.True(effectiveData2.Permissions[Permissions.Finance.ReceivablesSettle]);
        Assert.False(effectiveData2.Permissions[Permissions.Finance.DreView]);
        Assert.False(effectiveData2.Permissions[Permissions.Sales.Cancel]);
    }

    [Fact]
    public async Task E2E_Director_HasUniversalTenantAuthority_InEffectiveAccess()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var directorId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = directorId,
            TenantId = tenantId,
            Name = "Dr. Diretor",
            Email = "diretor@otica.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = true
        });

        var perm1 = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.Cancel, DisplayName = "Cancelar", Module = "Sales", IsActive = true };
        var perm2 = new Permission { Id = Guid.NewGuid(), Code = Permissions.Finance.DreView, DisplayName = "DRE", Module = "Finance", IsActive = true };
        db.Permissions.AddRange(perm1, perm2);
        await db.SaveChangesAsync();

        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);
        var branchAccess = new BranchAccessService(db);
        var controller = new AuthEffectiveAccessController(db, policyEngine, branchAccess);

        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", directorId.ToString()),
            new Claim("tenant_id", tenantId.ToString())
        }, "TestAuth"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var res = await controller.GetMyEffectiveAccess(default);
        var ok = Assert.IsType<OkObjectResult>(res);
        var effective = (EffectiveAccessResponse)ok.Value!.GetType().GetProperty("data")!.GetValue(ok.Value)!;

        Assert.True(effective.User.IsTenantDirector);
        Assert.True(effective.Permissions[Permissions.Sales.Cancel]);
        Assert.True(effective.Permissions[Permissions.Finance.DreView]);
        Assert.True(effective.Delegation.IsDirector);
    }

    [Fact]
    public async Task E2E_Gerente_BranchScope_And_DelegationCeiling_RespectsBoundaries()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var branchMatrizId = Guid.NewGuid();
        var branchFilial2Id = Guid.NewGuid();

        // 1. Criar Filiais
        db.Branches.AddRange(
            new Branch { Id = branchMatrizId, TenantId = tenantId, Name = "Matriz" },
            new Branch { Id = branchFilial2Id, TenantId = tenantId, Name = "Filial 2" }
        );

        // 2. Criar Gerente (Não Diretor)
        var manager = new User
        {
            Id = managerId,
            TenantId = tenantId,
            Name = "Roberto Gerente",
            Email = "gerente@otica.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false,
            PrimaryBranchId = branchMatrizId,
            AuthRevision = 1
        };
        db.Users.Add(manager);

        // Vínculo de filial explícito
        db.UserBranchAccesses.Add(new UserBranchAccess
        {
            TenantId = tenantId,
            UserId = managerId,
            BranchId = branchMatrizId,
            CreatedAt = DateTimeOffset.UtcNow
        });

        // 3. Permissões
        var permSalesView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.View, DisplayName = "Ver Vendas", Module = "Sales", IsActive = true };
        var permSalesCancel = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.Cancel, DisplayName = "Cancelar Venda", Module = "Sales", IsActive = true };
        var permSalesDiscount = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.DiscountApply, PolicyKey = "sales.discount.max_percent", DisplayName = "Desconto", Module = "Sales", IsActive = true };
        var permDreView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Finance.DreView, DisplayName = "DRE", Module = "Finance", IsActive = true };
        var permAdminUsers = new Permission { Id = Guid.NewGuid(), Code = Permissions.Admin.UsersView, DisplayName = "Ver Usuários", Module = "Admin", IsActive = true };

        db.Permissions.AddRange(permSalesView, permSalesCancel, permSalesDiscount, permDreView, permAdminUsers);

        // 4. Grupo "Gerentes de Loja" com Discount Limit = 25%
        var groupGerentes = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Gerentes de Loja",
            Description = "Acesso gerencial de filial",
            HierarchyLevel = 60
        };
        db.Profiles.Add(groupGerentes);

        db.ProfilePermissions.AddRange(
            new ProfilePermission { ProfileId = groupGerentes.Id, PermissionId = permSalesView.Id, AccessMode = "allow", TenantId = tenantId },
            new ProfilePermission { ProfileId = groupGerentes.Id, PermissionId = permSalesCancel.Id, AccessMode = "allow", TenantId = tenantId },
            new ProfilePermission { ProfileId = groupGerentes.Id, PermissionId = permSalesDiscount.Id, AccessMode = "allow", LimitValue = 25.0m, TenantId = tenantId },
            new ProfilePermission { ProfileId = groupGerentes.Id, PermissionId = permAdminUsers.Id, AccessMode = "allow", TenantId = tenantId }
        );

        db.UserProfiles.Add(new UserProfile
        {
            TenantId = tenantId,
            UserId = managerId,
            ProfileId = groupGerentes.Id
        });

        await db.SaveChangesAsync();

        // 5. Avaliar Effective Access
        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);
        var branchAccess = new BranchAccessService(db);
        var controller = new AuthEffectiveAccessController(db, policyEngine, branchAccess);

        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", managerId.ToString()),
            new Claim("tenant_id", tenantId.ToString())
        }, "TestAuth"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var res = await controller.GetMyEffectiveAccess(default);
        var ok = Assert.IsType<OkObjectResult>(res);
        var effective = (EffectiveAccessResponse)ok.Value!.GetType().GetProperty("data")!.GetValue(ok.Value)!;

        // Asserts do Gerente
        Assert.False(effective.User.IsTenantDirector);
        Assert.True(effective.Permissions[Permissions.Sales.View]);
        Assert.True(effective.Permissions[Permissions.Sales.Cancel]);
        Assert.True(effective.Permissions[Permissions.Admin.UsersView]);
        Assert.False(effective.Permissions[Permissions.Finance.DreView], "Gerente não deve possuir DRE automaticamente");

        // Policy de Desconto: Gerente tem 25% (maior que vendedor 10%)
        var discountPolicy = effective.Policies["sales.discount.max_percent"];
        Assert.True(discountPolicy.Configured);
        Assert.Equal(25.0m, discountPolicy.Value);

        // Branch Scope: apenas a Matriz
        Assert.Single(effective.Branches);
        Assert.Equal(branchMatrizId, effective.Branches[0].Id);

        // Scopes por recurso
        Assert.Equal("BRANCH", effective.Scopes["sales.view"].Type);
        Assert.Contains(branchMatrizId, effective.Scopes["sales.view"].BranchIds);

        // Delegation: Gerente não é diretor
        Assert.False(effective.Delegation.IsDirector);
    }
}
