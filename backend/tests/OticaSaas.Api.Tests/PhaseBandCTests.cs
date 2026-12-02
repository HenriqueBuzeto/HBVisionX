using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Policies;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class PhaseBandCTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    #region Pipeline & Audit Integration Tests

    [Fact]
    public async Task AuthorizationHandler_EnforcedMode_DeniesAndPersistsAudit()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Operador Sem Acesso",
            Email = "op@empresa.com",
            PasswordHash = "hash",
            Status = "active"
        });
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var inMemoryConfig = new Dictionary<string, string?> { ["Security:EnforcementMode"] = "Enforced" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(inMemoryConfig).Build();

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = tenantId.ToString();
        httpContext.Request.Path = "/api/v1/sales/123/cancel";
        httpContext.Request.Method = "POST";

        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("tenant_id", tenantId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        httpContext.User = claimsPrincipal;

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var handler = new EnterprisePermissionAuthorizationHandler(engine, accessor, db, configuration, NullLogger<EnterprisePermissionAuthorizationHandler>.Instance);

        var requirement = new PermissionRequirement(Permissions.Sales.Cancel);
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, claimsPrincipal, null);

        await handler.HandleAsync(authContext);

        Assert.True(authContext.HasFailed);
        Assert.False(authContext.HasSucceeded);

        // Validar persistência da auditoria
        var auditEvent = await db.SecurityAuditEvents.FirstOrDefaultAsync(e => e.TenantId == tenantId);
        Assert.NotNull(auditEvent);
        Assert.Equal("PERMISSION_DENIED", auditEvent.EventName);
        Assert.Equal("critical", auditEvent.Severity);

        using var jsonDoc = JsonDocument.Parse(auditEvent.Details!);
        var root = jsonDoc.RootElement;
        Assert.Equal(Permissions.Sales.Cancel, root.GetProperty("PermissionKey").GetString());
        Assert.Equal("POST", root.GetProperty("Method").GetString());
        Assert.Equal("/api/v1/sales/123/cancel", root.GetProperty("Endpoint").GetString());
        Assert.Equal("ENFORCED", root.GetProperty("Mode").GetString());
    }

    [Fact]
    public async Task AuthorizationHandler_ShadowMode_DeniesExecutionAndPersistsAudit()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Operador Shadow",
            Email = "op_shadow@empresa.com",
            PasswordHash = "hash",
            Status = "active"
        });
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        var inMemoryConfig = new Dictionary<string, string?> { ["Security:EnforcementMode"] = "Shadow" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(inMemoryConfig).Build();

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = tenantId.ToString();
        httpContext.Request.Path = "/api/v1/sales/123/cancel";
        httpContext.Request.Method = "POST";

        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("tenant_id", tenantId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        httpContext.User = claimsPrincipal;

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var handler = new EnterprisePermissionAuthorizationHandler(engine, accessor, db, configuration, NullLogger<EnterprisePermissionAuthorizationHandler>.Instance);

        var requirement = new PermissionRequirement(Permissions.Sales.Cancel);
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, claimsPrincipal, null);

        await handler.HandleAsync(authContext);

        Assert.False(authContext.HasSucceeded);
        Assert.True(authContext.HasFailed);

        // Validar persistência do evento de auditoria em modo Shadow
        var auditEvent = await db.SecurityAuditEvents.FirstOrDefaultAsync(e => e.TenantId == tenantId);
        Assert.NotNull(auditEvent);
        Assert.Equal("PERMISSION_DENIED", auditEvent.EventName);
        Assert.Equal("critical", auditEvent.Severity);

        using var jsonDoc = JsonDocument.Parse(auditEvent.Details!);
        var root = jsonDoc.RootElement;
        Assert.Equal(Permissions.Sales.Cancel, root.GetProperty("PermissionKey").GetString());
        Assert.Equal("ENFORCED", root.GetProperty("Mode").GetString());
        Assert.Equal("DENIED", root.GetProperty("Result").GetString());
    }

    #endregion

    #region GroupRevision & Delegation Tests

    [Fact]
    public async Task GroupRevision_InvalidatesCacheSnapshot_WithoutUpdatingUserTable()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var profileId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "João",
            Email = "joao@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            AuthRevision = 1
        };
        db.Users.Add(user);

        var perm = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Sales.Cancel,
            DisplayName = "Cancelar",
            Module = "Sales",
            Resource = "Pos",
            Action = "Cancel",
            RiskLevel = "CRITICAL",
            IsActive = true
        };
        db.Permissions.Add(perm);

        var profile = new Profile
        {
            Id = profileId,
            TenantId = tenantId,
            Name = "Vendedor Especial",
            Status = "active",
            GroupRevision = 1
        };
        db.Profiles.Add(profile);

        db.ProfilePermissions.Add(new ProfilePermission
        {
            TenantId = tenantId,
            ProfileId = profileId,
            PermissionId = perm.Id,
            AccessMode = "allow"
        });

        db.UserProfiles.Add(new UserProfile
        {
            TenantId = tenantId,
            UserId = userId,
            ProfileId = profileId
        });

        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var engine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);

        // 1. Primeira avaliação -> ALLOW
        var decision1 = await engine.EvaluateAsync(tenantId, userId, Permissions.Sales.Cancel, EnforcementMode.Enforced);
        Assert.True(decision1.Allowed);

        // 2. Diretor remove a permissão do grupo e incrementa GroupRevision
        var profilePerm = await db.ProfilePermissions.FirstAsync();
        db.ProfilePermissions.Remove(profilePerm);
        await db.SaveChangesAsync();

        await engine.InvalidateProfileCacheAsync(tenantId, profileId);

        // 3. Próxima avaliação -> Imediatamente DENY (sem atualizar a tabela de users!)
        var decision2 = await engine.EvaluateAsync(tenantId, userId, Permissions.Sales.Cancel, EnforcementMode.Enforced);
        Assert.False(decision2.Allowed);
    }

    [Fact]
    public async Task ManagementCeiling_SeparatesCanUse_FromCanGrant()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var managerId = Guid.NewGuid();

        // Gerente tem permissão operacional (stock.adjustment.approve), mas NÃO tem admin.permissions.manage
        var managerUser = new User
        {
            Id = managerId,
            TenantId = tenantId,
            Name = "Gerente Operacional",
            Email = "gerente@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            IsTenantDirector = false
        };
        db.Users.Add(managerUser);

        var permStockApprove = new Permission { Id = Guid.NewGuid(), Code = Permissions.Stock.AdjustmentApprove, DisplayName = "Aprovar Ajuste", Module = "Stock", Resource = "Adjustment", Action = "Approve", RiskLevel = "HIGH", IsActive = true };
        db.Permissions.Add(permStockApprove);

        var profile = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Gerente Estoque", Status = "active" };
        db.Profiles.Add(profile);

        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permStockApprove.Id, AccessMode = "allow" });
        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = managerId, ProfileId = profile.Id });

        await db.SaveChangesAsync();

        var guard = new ManagementCeilingGuard(db);

        // Gerente tenta delegar stock.adjustment.approve para outro usuário
        var (allowed, reason) = await guard.CanGrantPermissionsAsync(tenantId, managerId, new[] { Permissions.Stock.AdjustmentApprove });

        Assert.False(allowed);
        Assert.Contains("CanUse vs CanGrant", reason);
    }

    #endregion

    #region Data Scopes Tests

    [Fact]
    public async Task SalesScopeResolver_FiltersCorrectly_ByScope()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();

        db.Branches.AddRange(new Branch { Id=branchA,TenantId=tenantId,Name="A" },new Branch { Id=branchB,TenantId=tenantId,Name="B" });
        db.Users.Add(new User { Id=sellerId,TenantId=tenantId,PrimaryBranchId=branchA,Name="Seller",Email="seller@example.invalid",PasswordHash="test",Status="active" });
        await db.SaveChangesAsync();

        var branchAccess = new BranchAccessService(db);
        var resolver = new SalesScopeResolver(branchAccess);

        // Vendas no banco
        var saleOwnBranchA = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchA, CreatedBy = sellerId };
        var saleOtherBranchA = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchA, CreatedBy = Guid.NewGuid() };
        var saleOtherBranchB = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchB, CreatedBy = Guid.NewGuid() };
        var saleCrossTenant = new Sale { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), BranchId = branchA, CreatedBy = sellerId };

        var salesList = new List<Sale> { saleOwnBranchA, saleOtherBranchA, saleOtherBranchB, saleCrossTenant }.AsQueryable();

        // 1. OWN Scope
        var ownFilter = await resolver.BuildScopeFilterAsync(tenantId, sellerId, branchA, DataScopeType.Own);
        var ownResults = salesList.Where(ownFilter).ToList();
        Assert.Single(ownResults);
        Assert.Equal(saleOwnBranchA.Id, ownResults[0].Id);

        // 2. BRANCH Scope
        var branchFilter = await resolver.BuildScopeFilterAsync(tenantId, sellerId, branchA, DataScopeType.Branch);
        var branchResults = salesList.Where(branchFilter).ToList();
        Assert.Equal(2, branchResults.Count);
        Assert.DoesNotContain(branchResults, s => s.BranchId == branchB || s.TenantId != tenantId);

        // 3. TENANT Scope
        var tenantFilter = await resolver.BuildScopeFilterAsync(tenantId, sellerId, branchA, DataScopeType.Tenant);
        var tenantResults = salesList.Where(tenantFilter).ToList();
        Assert.Equal(2, tenantResults.Count);
        Assert.DoesNotContain(tenantResults,s=>s.BranchId==branchB);
        Assert.DoesNotContain(tenantResults, s => s.TenantId != tenantId);
    }

    [Fact]
    public async Task StockScopeResolver_DualEndedTransferValidation_Works()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var branchUnauthorized = Guid.NewGuid();

        db.Branches.AddRange(
            new Branch { Id = branchA, TenantId = tenantId, Name = "Filial Centro" },
            new Branch { Id = branchB, TenantId = tenantId, Name = "Filial Shopping" },
            new Branch { Id = branchUnauthorized, TenantId = tenantId, Name = "Filial Restrita" }
        );

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Operador Transferencia",
            Email = "op@transfer.com",
            PasswordHash = "hash",
            Status = "active",
            PrimaryBranchId = branchA
        });

        // Concede acesso explícito à Filial B
        db.UserBranchAccesses.Add(new UserBranchAccess
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            BranchId = branchB
        });

        await db.SaveChangesAsync();

        var branchAccess = new BranchAccessService(db);
        var stockResolver = new StockScopeResolver(branchAccess);

        // Transferência entre BranchA e BranchB -> Permitida
        var (allowedValid, _) = await stockResolver.ValidateTransferScopeAsync(tenantId, userId, branchA, branchB);
        Assert.True(allowedValid);

        // Transferência de BranchA para BranchUnauthorized -> Bloqueada
        var (allowedBlocked, reason) = await stockResolver.ValidateTransferScopeAsync(tenantId, userId, branchA, branchUnauthorized);
        Assert.False(allowedBlocked);
        Assert.Contains("destino", reason);
    }

    [Fact]
    public async Task WorkOrderScopeResolver_CrossBranchIDOR_IsBlocked()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var workOrderInBranchB = Guid.NewGuid();

        db.Branches.AddRange(
            new Branch { Id = branchA, TenantId = tenantId, Name = "Filial A" },
            new Branch { Id = branchB, TenantId = tenantId, Name = "Filial B" }
        );

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Vendedor Filial A",
            Email = "vendedorA@empresa.com",
            PasswordHash = "hash",
            Status = "active",
            PrimaryBranchId = branchA
        });

        var rxSnapshot = new OpticalPrescriptionSnapshot(
            null, null, "Dr. Smith", "CRM 1234", null, null,
            new OpticalEyePrescription(-1.0m, -0.5m, 180, 0),
            new OpticalEyePrescription(-1.25m, 0, null, 0)
        );

        var os = new OpticalServiceOrder(
            tenantId,
            branchB,
            "OS-2026-001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddDays(7),
            rxSnapshot,
            new ServiceOrderMeasurements(32m, 32m, 64m, null, null, null),
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(os, workOrderInBranchB);

        db.OpticalServiceOrders.Add(os);
        await db.SaveChangesAsync();

        var branchAccess = new BranchAccessService(db);
        var osResolver = new WorkOrderScopeResolver(db, branchAccess);

        var (allowed, reason) = await osResolver.ValidateAccessByIdAsync(tenantId, userId, workOrderInBranchB);

        Assert.False(allowed);
        Assert.Contains("Cross-Branch IDOR", reason);
    }

    #endregion

    #region Policy Engine Tests

    [Fact]
    public async Task PolicyEngine_SalesDiscount_ValidatesLimit_AndOverride()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = sellerId,
            TenantId = tenantId,
            Name = "Vendedor Balcão",
            Email = "vendedor@otica.com",
            PasswordHash = "hash",
            Status = "active"
        });

        var permDiscountApply = new Permission
        {
            Id = Guid.NewGuid(),
            Code = Permissions.Sales.DiscountApply,
            DisplayName = "Aplicar Desconto",
            PolicyKey = "sales.discount.max_percent",
            IsActive = true
        };
        db.Permissions.Add(permDiscountApply);

        var profile = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Vendedor Padrao", Status = "active" };
        db.Profiles.Add(profile);

        // Limite de 10% no grupo
        db.ProfilePermissions.Add(new ProfilePermission
        {
            TenantId = tenantId,
            ProfileId = profile.Id,
            PermissionId = permDiscountApply.Id,
            AccessMode = "allow",
            LimitValue = 10.0m
        });

        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = sellerId, ProfileId = profile.Id });

        await db.SaveChangesAsync();

        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);

        // 1. Desconto de 7% (dentro do limite de 10%) -> ALLOW
        var res1 = await policyEngine.EvaluateSalesDiscountAsync(tenantId, sellerId, 7.0m, hasDiscountApplyPerm: true, hasDiscountOverridePerm: false);
        Assert.True(res1.Allowed);
        Assert.Equal("ALLOW", res1.Status);

        // 2. Desconto de 10% (exato no limite) -> ALLOW
        var res2 = await policyEngine.EvaluateSalesDiscountAsync(tenantId, sellerId, 10.0m, hasDiscountApplyPerm: true, hasDiscountOverridePerm: false);
        Assert.True(res2.Allowed);

        // 3. Desconto de 15% sem override -> DENY_POLICY_LIMIT_EXCEEDED
        var res3 = await policyEngine.EvaluateSalesDiscountAsync(tenantId, sellerId, 15.0m, hasDiscountApplyPerm: true, hasDiscountOverridePerm: false);
        Assert.False(res3.Allowed);
        Assert.Equal("DENY_POLICY_LIMIT_EXCEEDED", res3.Status);

        // 4. Desconto de 15% COM sales.discount.override -> ALLOW
        var res4 = await policyEngine.EvaluateSalesDiscountAsync(tenantId, sellerId, 15.0m, hasDiscountApplyPerm: true, hasDiscountOverridePerm: true);
        Assert.True(res4.Allowed);
        Assert.Equal("DISCOUNT_OVERRIDE", res4.Source);
    }

    [Fact]
    public async Task PolicyEngine_MultipleGroups_MaxResolutionStrategy_AppliesHighestLimit()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Vendedor & Supervisor",
            Email = "multi@otica.com",
            PasswordHash = "hash",
            Status = "active"
        });

        var permDiscount = new Permission { Id = Guid.NewGuid(), Code = Permissions.Sales.DiscountApply, PolicyKey = "sales.discount.max_percent", IsActive = true };
        db.Permissions.Add(permDiscount);

        var profileSeller = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Vendedor", Status = "active" };
        var profileSupervisor = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supervisor", Status = "active" };
        db.Profiles.AddRange(profileSeller, profileSupervisor);

        // Grupo Vendedor: 5%
        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileSeller.Id, PermissionId = permDiscount.Id, LimitValue = 5.0m });
        // Grupo Supervisor: 12%
        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profileSupervisor.Id, PermissionId = permDiscount.Id, LimitValue = 12.0m });

        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = userId, ProfileId = profileSeller.Id });
        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = userId, ProfileId = profileSupervisor.Id });

        await db.SaveChangesAsync();

        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);

        var resolvedLimit = await policyEngine.ResolveNumericPolicyLimitAsync(tenantId, userId, "sales.discount.max_percent");

        // Estratégia MAX definida para sales.discount.max_percent -> 12%
        Assert.Equal(12.0m, resolvedLimit);
    }

    [Fact]
    public async Task PolicyEngine_PurchaseApproval_AndCashWithdrawal_LimitsWork()
    {
        using var db = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = userId,
            TenantId = tenantId,
            Name = "Comprador e Caixa",
            Email = "user@otica.com",
            PasswordHash = "hash",
            Status = "active"
        });

        var permPurchase = new Permission { Id = Guid.NewGuid(), Code = Permissions.Purchases.Approve, PolicyKey = "purchases.approval.max_amount", IsActive = true };
        var permWithdraw = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.WithdrawCreate, PolicyKey = "cash.withdraw.max_amount", IsActive = true };
        db.Permissions.AddRange(permPurchase, permWithdraw);

        var profile = new Profile { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Operador", Status = "active" };
        db.Profiles.Add(profile);

        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permPurchase.Id, LimitValue = 10000.0m });
        db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permWithdraw.Id, LimitValue = 500.0m });

        db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = userId, ProfileId = profile.Id });
        await db.SaveChangesAsync();

        var policyEngine = new PolicyEngine(db, NullLogger<PolicyEngine>.Instance);

        // Compra de R$ 8.000 (abaixo de R$ 10.000) -> ALLOW
        var resPurchaseOk = await policyEngine.EvaluatePurchaseApprovalAsync(tenantId, userId, 8000.0m, hasApprovePerm: true);
        Assert.True(resPurchaseOk.Allowed);

        // Compra de R$ 15.000 (acima de R$ 10.000) -> DENY
        var resPurchaseDenied = await policyEngine.EvaluatePurchaseApprovalAsync(tenantId, userId, 15000.0m, hasApprovePerm: true);
        Assert.False(resPurchaseDenied.Allowed);

        // Sangria de R$ 300 (abaixo de R$ 500) -> ALLOW
        var resWithdrawOk = await policyEngine.EvaluateCashWithdrawalAsync(tenantId, userId, 300.0m, hasWithdrawPerm: true);
        Assert.True(resWithdrawOk.Allowed);

        // Sangria de R$ 800 (acima de R$ 500) -> DENY
        var resWithdrawDenied = await policyEngine.EvaluateCashWithdrawalAsync(tenantId, userId, 800.0m, hasWithdrawPerm: true);
        Assert.False(resWithdrawDenied.Allowed);
    }

    #endregion
}
