using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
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

public class Wave1OperationalFlowTests : PostgresTestBase
{
    private void SetHttpContext(ControllerBase controller, Guid tenantId, Guid userId, string? role = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-ID"] = tenantId.ToString();
        httpContext.Request.Headers["X-User-ID"] = userId.ToString();
        var claims = new List<System.Security.Claims.Claim>
        {
            new("tenant_id", tenantId.ToString()),
            new("sub", userId.ToString()),
            new("user_id", userId.ToString())
        };
        if (!string.IsNullOrEmpty(role))
        {
            claims.Add(new(System.Security.Claims.ClaimTypes.Role, role));
        }
        httpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(claims, "TestAuth"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }

    [Fact]
    public async Task CreateUser_AtomicWorkflow_Succeeds_And_Sets_All_Relations()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await SeedRequiredRelationsAsync(db, tenantId, branchId);

        var directorUser = new User
        {
            Id = actorUserId,
            TenantId = tenantId,
            Email = $"director_{Guid.NewGuid():N}@otica.com",
            Name = "Director User",
            IsTenantDirector = true,
            Status = "active"
        };
        db.Users.Add(directorUser);

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = $"Vendedor Master {Guid.NewGuid():N}",
            HierarchyLevel = 20,
            Status = "active",
            GroupRevision = 1,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Profiles.Add(profile);
        await db.SaveChangesAsync();

        var ceilingGuard = new ManagementCeilingGuard(db);
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var permEngine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);
        var controller = new AdminUsersController(db, ceilingGuard, permEngine, NullLogger<AdminUsersController>.Instance);
        SetHttpContext(controller, tenantId, actorUserId);

        var userEmail = $"vendedor_{Guid.NewGuid():N}@otica.com";
        var request = new CreateUserDto
        {
            Email = userEmail,
            Name = "João Vendedor",
            FirstName = "João",
            LastName = "Vendedor",
            PrimaryBranchId = branchId,
            BranchIds = new List<Guid> { branchId },
            ProfileIds = new List<Guid> { profile.Id },
            Password = "Password123!"
        };

        var result = await controller.Create(request, CancellationToken.None);
        var createdResult = result.Result as ObjectResult;
        createdResult.Should().NotBeNull();
        createdResult!.StatusCode.Should().Be(201);

        // Validar persistência atômica no banco PostgreSQL
        var savedUser = await db.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Email == userEmail);
        savedUser.Should().NotBeNull();
        savedUser!.IsTenantDirector.Should().BeFalse("Usuário comum nunca pode nascer como Diretor no fluxo de criação");
        savedUser.PrimaryBranchId.Should().Be(branchId);
        BCrypt.Net.BCrypt.Verify("Password123!", savedUser.PasswordHash).Should().BeTrue();

        var userProfiles = await db.UserProfiles.Where(up => up.TenantId == tenantId && up.UserId == savedUser.Id).ToListAsync();
        userProfiles.Should().HaveCount(1);
        userProfiles.First().ProfileId.Should().Be(profile.Id);

        var userBranches = await db.UserBranchAccesses.Where(ub => ub.TenantId == tenantId && ub.UserId == savedUser.Id).ToListAsync();
        userBranches.Should().HaveCount(1);
        userBranches.First().BranchId.Should().Be(branchId);

        var auditLog = await db.AuditEvents.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EntityId == savedUser.Id && a.Action == "user.created");
        auditLog.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_Returns_409_Conflict()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await SeedRequiredRelationsAsync(db, tenantId, branchId);

        var existingEmail = $"duplicado_{Guid.NewGuid():N}@otica.com";
        db.Users.Add(new User
        {
            Id = actorUserId,
            TenantId = tenantId,
            Email = $"director_{Guid.NewGuid():N}@otica.com",
            Name = "Director User",
            IsTenantDirector = true,
            Status = "active"
        });

        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = existingEmail,
            Name = "Existing User",
            Status = "active"
        });
        await db.SaveChangesAsync();

        var ceilingGuard = new ManagementCeilingGuard(db);
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var permEngine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);
        var controller = new AdminUsersController(db, ceilingGuard, permEngine, NullLogger<AdminUsersController>.Instance);
        SetHttpContext(controller, tenantId, actorUserId);

        var request = new CreateUserDto
        {
            Email = existingEmail,
            Name = "Novo Usuario"
        };

        var result = await controller.Create(request, CancellationToken.None);
        var conflictResult = result.Result as ConflictObjectResult;
        conflictResult.Should().NotBeNull();
        conflictResult!.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task CreateGroup_With_Initial_Permissions_Succeeds_And_Logs_Audit()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await SeedRequiredRelationsAsync(db, tenantId, branchId);

        db.Users.Add(new User
        {
            Id = actorUserId,
            TenantId = tenantId,
            Email = $"director_{Guid.NewGuid():N}@otica.com",
            Name = "Director User",
            IsTenantDirector = true,
            Status = "active"
        });

        var perm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == Permissions.Customers.View);
        if (perm == null)
        {
            perm = new Permission
            {
                Id = Guid.NewGuid(),
                Code = Permissions.Customers.View,
                DisplayName = "Visualizar Clientes",
                Module = "Customers",
                RiskLevel = "LOW",
                IsActive = true
            };
            db.Permissions.Add(perm);
            await db.SaveChangesAsync();
        }

        var ceilingGuard = new ManagementCeilingGuard(db);
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var permEngine = new PermissionEngine(db, cache, NullLogger<PermissionEngine>.Instance);
        var controller = new EnterpriseAdminGroupsController(db, permEngine, ceilingGuard, NullLogger<EnterpriseAdminGroupsController>.Instance);
        SetHttpContext(controller, tenantId, actorUserId);

        var groupName = $"Atendentes_{Guid.NewGuid():N}";
        var cmd = new CreateGroupCommand(
            Name: groupName,
            Description: "Grupo de frente de loja",
            Status: "active",
            HierarchyLevel: 30,
            Permissions: new List<UpdateGroupPermissionItem>
            {
                new(Permissions.Customers.View, "allow", null, null)
            }
        );

        var result = await controller.CreateGroup(cmd, CancellationToken.None);
        var createdResult = result as CreatedAtActionResult;
        createdResult.Should().NotBeNull();

        var profile = await db.Profiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Name == groupName);
        profile.Should().NotBeNull();
        profile!.Version.Should().Be(1);
        profile.GroupRevision.Should().Be(1);

        var grants = await db.ProfilePermissions.Where(pp => pp.TenantId == tenantId && pp.ProfileId == profile.Id).ToListAsync();
        grants.Should().HaveCount(1);
        grants.First().PermissionId.Should().Be(perm.Id);

        var audit = await db.AuditEvents.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EntityId == profile.Id && a.Action == "group.created");
        audit.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateCustomer_Normalizes_CPF_Checks_Uniqueness_And_Logs_Audit()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await SeedRequiredRelationsAsync(db, tenantId, branchId);

        var controller = new CustomersController(db);
        SetHttpContext(controller, tenantId, actorUserId);

        var uniqueNumber = new Random().Next(100000000, 999999999);
        var rawCpf = $"{uniqueNumber:D9}00";
        var formattedCpf = $"{rawCpf.Substring(0,3)}.{rawCpf.Substring(3,3)}.{rawCpf.Substring(6,3)}-{rawCpf.Substring(9,2)}";
        var email = $"maria_{Guid.NewGuid():N}@gmail.com";

        var request = new CreateCustomerRequest(
            Name: "Maria Silva",
            Cpf: formattedCpf,
            Rg: "MG-123456",
            BirthDate: new DateOnly(1990, 5, 20),
            Gender: "F",
            Email: email.ToUpperInvariant(),
            Phone: "(11) 98888-7777",
            Whatsapp: "11988887777",
            Address: "Rua das Flores, 100",
            Tags: new[] { "vip", "otica" },
            Notes: "Cliente preferencial",
            OriginBranchId: branchId,
            InsuranceId: null,
            CustomerType: "individual"
        );

        var result = await controller.Create(request, CancellationToken.None);
        var createdResult = result.Result as CreatedAtActionResult;
        createdResult.Should().NotBeNull();

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Email == email.ToLowerInvariant());
        customer.Should().NotBeNull();
        customer!.Cpf.Should().Be(rawCpf, "CPF deve ser normalizado para dígitos numéricos");
        customer.Email.Should().Be(email.ToLowerInvariant(), "Email deve ser normalizado para minúsculas");
        customer.OriginBranchId.Should().Be(branchId);

        var audit = await db.AuditEvents.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EntityId == customer.Id && a.Action == "customer.created");
        audit.Should().NotBeNull();

        // Tentativa de criar duplicado com mesma formatação ou sem pontuação deve retornar 409 Conflict
        var dupRequest = new CreateCustomerRequest(
            Name: "Outra Maria",
            Cpf: rawCpf,
            Rg: null,
            BirthDate: null,
            Gender: null,
            Email: $"outra_{Guid.NewGuid():N}@gmail.com",
            Phone: null,
            Whatsapp: null,
            Address: null,
            Tags: null,
            Notes: null,
            OriginBranchId: branchId,
            InsuranceId: null,
            CustomerType: "individual"
        );

        var dupResult = await controller.Create(dupRequest, CancellationToken.None);
        var conflictResult = dupResult.Result as ConflictObjectResult;
        conflictResult.Should().NotBeNull();
        conflictResult!.StatusCode.Should().Be(409);
    }
}
