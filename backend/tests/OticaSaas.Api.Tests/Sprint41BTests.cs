using OticaSaas.Api.Security;
using System.Text;
using System.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Api.Common;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Services;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint41BTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_41b_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private CustomerPortalAuthController CreateAuthController(AppDbContext db, JwtTokenService jwtTokenService, PublicTrackingRateLimiter rateLimiter)
    {
        var controller = new CustomerPortalAuthController(db, jwtTokenService, rateLimiter, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        controller.HttpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
        return controller;
    }

    private CustomerPortalController CreateCustomerController(AppDbContext db, CustomerConsentService consentService, ClaimsPrincipal principal)
    {
        var audit = new AuditLogService(db);
        var services = new ServiceCollection();
        services.AddSingleton(audit);
        var provider = services.BuildServiceProvider();

        var controller = new CustomerPortalController(db, consentService, audit, provider);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };
        controller.HttpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
        return controller;
    }

    private ClaimsPrincipal CreateCustomerPrincipal(Guid customerId, Guid tenantId, string email)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, customerId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, "customer")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task Customer_CannotAccessOtherCustomerPurchases()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();

        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerA, TotalAmount = 100, Status = "paid", SoldAt = DateTime.UtcNow });
        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerB, TotalAmount = 200, Status = "pending", SoldAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerA, tenantId, "customerA@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.GetPurchases(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var list = (okRes!.Value as IEnumerable<object>).ToList();
        list.Should().HaveCount(1);
    }

    [Fact]
    public async Task Customer_CannotAccessOtherTenantData()
    {
        using var db = CreateContext();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var customerA = Guid.NewGuid();

        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = tenant1, CustomerId = customerA, TotalAmount = 100, Status = "paid", SoldAt = DateTime.UtcNow });
        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = tenant2, CustomerId = customerA, TotalAmount = 200, Status = "pending", SoldAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerA, tenant1, "customerA@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.GetPurchases(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var list = (okRes!.Value as IEnumerable<object>).ToList();
        list.Should().HaveCount(1);
    }

    [Fact]
    public async Task Customer_Login_RequiresConfirmedEmail()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Email = "test@example.com",
            PasswordHash = PasswordHasher.Hash("SecurePass123"),
            EmailConfirmed = false,
            IsActive = true
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var services = new ServiceCollection();
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);
        var res = await controller.Login(new CustomerLoginRequest { Email = "test@example.com", Password = "SecurePass123" }, CancellationToken.None);

        res.Should().BeOfType<BadRequestObjectResult>();
        var badRes = res as BadRequestObjectResult;
        badRes!.Value.Should().Be("E-mail não confirmado.");
    }

    [Fact]
    public async Task Customer_ResetPassword_ExpiresCorrectly()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var token = Guid.NewGuid().ToString("N");
        using var sha256 = SHA256.Create();
        var tokenHash = Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(token)));

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Email = "test@example.com",
            PasswordHash = PasswordHasher.Hash("SecurePass123"),
            EmailConfirmed = true,
            IsActive = true,
            PasswordResetTokenHash = tokenHash,
            PasswordResetExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5) // Expired
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);
        var res = await controller.ResetPassword(new ResetPasswordRequest { Token = token, NewPassword = "NewSecurePass123" }, CancellationToken.None);

        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Customer_CanOnlyDownloadOwnDocuments()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();

        var prescriptionB = new Prescription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerB,
            ExamDate = DateTime.UtcNow
        };
        db.Prescriptions.Add(prescriptionB);
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerA, tenantId, "customerA@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.DownloadPrivateDocument(prescriptionB.Id, "prescription", CancellationToken.None);
        res.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task Customer_DependentHierarchy_IsRespected()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerResponsible = Guid.NewGuid();
        var customerDependent = Guid.NewGuid();

        db.CustomerDependents.Add(new CustomerDependent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ResponsibleCustomerId = customerResponsible,
            DependentCustomerId = customerDependent,
            Relationship = "son"
        });

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerDependent,
            TotalAmount = 150,
            Status = "paid",
            SoldAt = DateTime.UtcNow
        };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);

        // Responsible queries -> sees dependent's sale
        var principalResp = CreateCustomerPrincipal(customerResponsible, tenantId, "resp@example.com");
        var controllerResp = CreateCustomerController(db, consentService, principalResp);
        var resResp = await controllerResp.GetPurchases(CancellationToken.None);
        var okResResp = resResp as OkObjectResult;
        (okResResp!.Value as IEnumerable<object>).Should().HaveCount(1);

        // Dependent queries -> cannot see responsible's sales if responsible has one
        db.Sales.Add(new Sale { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerResponsible, TotalAmount = 300, SoldAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var principalDep = CreateCustomerPrincipal(customerDependent, tenantId, "dep@example.com");
        var controllerDep = CreateCustomerController(db, consentService, principalDep);
        var resDep = await controllerDep.GetPurchases(CancellationToken.None);
        var okResDep = resDep as OkObjectResult;
        (okResDep!.Value as IEnumerable<object>).Should().HaveCount(1); // Sees only own
    }

    [Fact]
    public async Task Customer_Consent_IsRecorded()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerId, tenantId, "cust@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.SaveConsent(new SaveConsentDto { Type = "sms", Accepted = true }, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var consents = await db.CustomerConsents.Where(c => c.CustomerId == customerId && c.AcceptsSms == true).ToListAsync();
        consents.Should().HaveCount(1);
        consents.First().AcceptsSms.Should().BeTrue();

        // Revoke
        await controller.RevokeConsent("sms", CancellationToken.None);
        var updatedConsent = await db.CustomerConsents.FirstOrDefaultAsync(c => c.CustomerId == customerId);
        updatedConsent.Should().NotBeNull();
        updatedConsent!.AcceptsSms.Should().BeFalse();
    }

    [Fact]
    public async Task Customer_Portal_RequiresAuthentication()
    {
        using var db = CreateContext();
        var consentService = new CustomerConsentService(db);
        var principal = new ClaimsPrincipal(new ClaimsIdentity()); // Empty principal

        var controller = CreateCustomerController(db, consentService, principal);

        Func<Task> act = async () => await controller.GetMe(CancellationToken.None);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Customer_Logout_RevokesRefreshToken()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        var rawToken = "my_refresh_token_to_test";
        using var sha256 = SHA256.Create();
        var tokenHash = Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(rawToken)));

        var session = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerPortalAccountId = accountId,
            TokenHash = tokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.CustomerPortalRefreshTokens.Add(session);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);
        var res = await controller.Logout(new OticaSaas.Api.Controllers.PortalLogoutRequest { RefreshToken = rawToken }, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updatedSession = await db.CustomerPortalRefreshTokens.FirstAsync(x => x.TokenHash == tokenHash);
        updatedSession.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Customer_CannotEnumerateResources()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerId, tenantId, "customer@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var randomId = Guid.NewGuid();
        var res = await controller.DownloadPrivateDocument(randomId, "prescription", CancellationToken.None);
        res.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task Customer_ForgotPassword_RateLimited()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Email = "ratelimit@example.com",
            PasswordHash = "hashed",
            IsActive = true
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);

        for (int i = 0; i < 5; i++)
        {
            var res = await controller.ForgotPassword(new ForgotPasswordRequest { Email = "ratelimit@example.com" }, CancellationToken.None);
            res.Should().BeOfType<OkObjectResult>();
        }

        var rateLimitRes = await controller.ForgotPassword(new ForgotPasswordRequest { Email = "ratelimit@example.com" }, CancellationToken.None);
        rateLimitRes.Should().BeOfType<ObjectResult>();
        var objRes = rateLimitRes as ObjectResult;
        objRes!.StatusCode.Should().Be(429);
    }

    [Fact]
    public async Task Customer_RefreshToken_CanBeRevoked()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        var rawToken = "token_to_revoke_specifically";
        using var sha256 = SHA256.Create();
        var tokenHash = Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(rawToken)));

        var session = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerPortalAccountId = accountId,
            TokenHash = tokenHash,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.CustomerPortalRefreshTokens.Add(session);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);
        var res = await controller.Logout(new OticaSaas.Api.Controllers.PortalLogoutRequest { RefreshToken = rawToken }, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updatedSession = await db.CustomerPortalRefreshTokens.FirstAsync(x => x.TokenHash == tokenHash);
        updatedSession.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Customer_LogoutAll_RevokesAllSessions()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Email = "logoutall@example.com",
            PasswordHash = "hash",
            IsActive = true
        };
        db.CustomerPortalAccounts.Add(account);

        var session1 = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerPortalAccountId = account.Id,
            TokenHash = "hash1",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            CreatedAt = DateTimeOffset.UtcNow
        };
        var session2 = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerPortalAccountId = account.Id,
            TokenHash = "hash2",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.CustomerPortalRefreshTokens.AddRange(session1, session2);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var principal = CreateCustomerPrincipal(customerId, tenantId, "logoutall@example.com");
        var controller = CreateAuthController(db, jwtService, rateLimiter);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };

        var res = await controller.LogoutAll(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var sessions = await db.CustomerPortalRefreshTokens.Where(x => x.CustomerPortalAccountId == account.Id).ToListAsync();
        sessions.Should().OnlyContain(x => x.RevokedAt != null);
    }

    [Fact]
    public async Task Customer_Dependent_CannotHaveTwoResponsibles()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var responsible1 = Guid.NewGuid();
        var responsible2 = Guid.NewGuid();
        var dependent = Guid.NewGuid();

        db.CustomerDependents.Add(new CustomerDependent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ResponsibleCustomerId = responsible1,
            DependentCustomerId = dependent,
            Relationship = "son"
        });
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(responsible2, tenantId, "resp2@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.AddDependent(new AddDependentRequest { DependentCustomerId = dependent, Relationship = "son" }, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Customer_CannotSelfReferenceAsDependent()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var consentService = new CustomerConsentService(db);
        var principal = CreateCustomerPrincipal(customerId, tenantId, "resp@example.com");
        var controller = CreateCustomerController(db, consentService, principal);

        var res = await controller.AddDependent(new AddDependentRequest { DependentCustomerId = customerId, Relationship = "self" }, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Customer_PasswordResetToken_IsStoredHashed()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            Email = "hashedtoken@example.com",
            PasswordHash = "hash",
            IsActive = true
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var jwtService = new JwtTokenService(config);

        var controller = CreateAuthController(db, jwtService, rateLimiter);
        var res = await controller.ForgotPassword(new ForgotPasswordRequest { Email = "hashedtoken@example.com" }, CancellationToken.None);
        
        var okRes = res as OkObjectResult;
        okRes.Should().NotBeNull();
        
        // Retrieve the generated raw token
        var prop = okRes!.Value!.GetType().GetProperty("token");
        string rawToken = (string)prop!.GetValue(okRes.Value)!;

        var updatedAccount = await db.CustomerPortalAccounts.FirstAsync(x => x.CustomerId == customerId);
        updatedAccount.PasswordResetTokenHash.Should().NotBeNull();
        updatedAccount.PasswordResetTokenHash.Should().NotBe(rawToken); // It's hashed!
    }
}








