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
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint92Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_92_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task Account_LocksOut_AfterMaxFailedAttempts()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Email = "c1@example.com"
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        // 5 failures
        for (int i = 0; i < 5; i++)
        {
            await securityService.RegisterFailedAttemptAsync(account, "1.1.1.1", "Mozilla", CancellationToken.None);
        }

        var isLocked = await securityService.IsLockedOutAsync(account, CancellationToken.None);
        isLocked.Should().BeTrue();

        var auditLogs = await db.SecurityAuditEvents.ToListAsync();
        auditLogs.Should().ContainSingle(x => x.EventName == "account_locked");
    }

    [Fact]
    public async Task Lockout_ExpiresAfterTimeWindow()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(-5) // Expired 5 mins ago
        };

        var isLocked = await securityService.IsLockedOutAsync(account, CancellationToken.None);
        isLocked.Should().BeFalse();
    }

    [Fact]
    public async Task Session_FlaggedAsAnomaly_WhenFingerprintChanges()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var token = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            DeviceFingerprint = "fingerprint-old"
        };
        db.CustomerPortalRefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var risk = await securityService.AssessSessionRiskAsync(token, "fingerprint-new", "1.1.1.1", "Mozilla", CancellationToken.None);
        risk.Should().Be("Medium Risk");

        var audit = await db.SecurityAuditEvents.FirstAsync();
        audit.EventName.Should().Be("session_anomaly");
        audit.Severity.Should().Be("warning");
    }

    [Fact]
    public async Task RefreshToken_IsRevoked_WhenHighRiskAnomalyDetected()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var token = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            IpAddress = "Brazil-IP",
            DeviceFingerprint = "fingerprint"
        };
        db.CustomerPortalRefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var risk = await securityService.AssessSessionRiskAsync(token, "fingerprint", "Europe-IP", "Mozilla", CancellationToken.None);
        risk.Should().Be("High Risk");

        token.RevokedAt.Should().NotBeNull();
        var audit = await db.SecurityAuditEvents.FirstAsync();
        audit.EventName.Should().Be("geo_anomaly");
        audit.Severity.Should().Be("critical");
    }

    [Fact]
    public async Task SecurityAuditEvent_IsGenerated_WhenAccountLocked()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid()
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        for (int i = 0; i < 5; i++)
        {
            await securityService.RegisterFailedAttemptAsync(account, "1.1.1.1", "Chrome", CancellationToken.None);
        }

        var events = await db.SecurityAuditEvents.ToListAsync();
        events.Any(e => e.EventName == "account_locked").Should().BeTrue();
    }

    [Fact]
    public async Task GeoAnomaly_IsClassifiedAsHighRisk()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var token = new CustomerPortalRefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            IpAddress = "Brazil-IP"
        };

        var risk = await securityService.AssessSessionRiskAsync(token, "fingerprint", "Europe-IP", "Chrome", CancellationToken.None);
        risk.Should().Be("High Risk");
    }

    [Fact]
    public async Task FailedAttempts_Reset_AfterSuccessfulLogin()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var account = new CustomerPortalAccount
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            FailedLoginAttempts = 3,
            LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15)
        };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        await securityService.ResetFailedAttemptsAsync(account, CancellationToken.None);
        account.FailedLoginAttempts.Should().Be(0);
        account.LockoutEnd.Should().BeNull();
    }

    [Fact]
    public void PIIFields_AreMasked_InAuditLogs()
    {
        using var db = CreateContext();
        var securityService = new SecurityService(db);

        var maskedCpf = securityService.MaskPiiField("123.456.789-00", PiiClassification.Restricted);
        maskedCpf.Should().Be("***.***.***-**");

        var maskedEmail = securityService.MaskPiiField("henrique@example.com", PiiClassification.Restricted);
        maskedEmail.Should().Be("h***@example.com");

        var maskedPhone = securityService.MaskPiiField("(11) 99999-9999", PiiClassification.Confidential);
        maskedPhone.Should().Be("*****_****");
    }
}
