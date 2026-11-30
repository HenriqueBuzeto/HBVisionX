using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Api.Common;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class P0IdentityTests
{
    [Fact]
    public void TenantContext_UsesVerifiedClaim_NotHeader()
    {
        var tenant = Guid.NewGuid();
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Tenant-Id"] = Guid.NewGuid().ToString();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("tenant_id", tenant.ToString()) }, "test"));
        var current = new CurrentTenant(new HttpContextAccessor { HttpContext = context });
        Assert.Equal(tenant, current.TenantId);
        Assert.True(current.IsAuthenticated);
        context.User = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.Null(current.TenantId);
        Assert.False(current.IsAuthenticated);
    }

    [Fact]
    public void UserSerialization_DoesNotExposeCredentialHashes()
    {
        var json = JsonSerializer.Serialize(new User { PasswordHash = "password-test", PinHash = "pin-test", SupervisorCodeHash = "supervisor-test" });
        Assert.DoesNotContain("password-test", json);
        Assert.DoesNotContain("pin-test", json);
        Assert.DoesNotContain("supervisor-test", json);
    }
}

public sealed class P0SalesDatabaseBoundaryTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;
    public P0SalesDatabaseBoundaryTests(PostgresTestBase fixture) => _fixture = fixture;

    [Fact]
    public async Task Migration_RejectsSaleReferencingBranchFromOtherTenant()
    {
        using var db = _fixture.CreateContext();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        db.Tenants.AddRange(new Tenant { Id = a, Name = "A" }, new Tenant { Id = b, Name = "B" });
        db.Branches.AddRange(new Branch { Id = branchA, TenantId = a, Name = "A" }, new Branch { Id = branchB, TenantId = b, Name = "B" });
        await db.SaveChangesAsync();

        // Positive control: equivalent same-tenant sale is accepted.
        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = a, BranchId = branchA, Status = "draft" });
        await db.SaveChangesAsync();

        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = a, BranchId = branchB, Status = "draft" });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var pg = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        Assert.Equal("fk_p0_sales_branch", pg.ConstraintName);
    }
}
