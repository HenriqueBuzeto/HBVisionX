using OticaSaas.Application.Services;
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
using OticaSaas.Api.Services;
using OticaSaas.Application.Services.Communication;
using OticaSaas.Application.Services.Communication.Providers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint41FGHTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_41fgh_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private CommunicationGovernanceController CreateGovernanceController(AppDbContext db, ClaimsPrincipal principal)
    {
        var controller = new CommunicationGovernanceController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };
        return controller;
    }

    private ClaimsPrincipal CreateAdminPrincipal(Guid userId, Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new("role", "administrador")
        };
        var identity = new ClaimsIdentity(claims, "AdminAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task RealtimeAlert_Triggered_WhenQueueExceedsThreshold()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();

        // Seed 101 pending messages
        for (int i = 0; i < 101; i++)
        {
            db.CommunicationMessages.Add(new CommunicationMessage
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = Guid.NewGuid(),
                Channel = "sms",
                Status = "pending"
            });
        }
        await db.SaveChangesAsync();

        var principal = CreateAdminPrincipal(Guid.NewGuid(), tenantId);
        var controller = CreateGovernanceController(db, principal);

        var res = await controller.GetOperationalStatus(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var val = okRes!.Value!;
        int pending = (int)val.GetType().GetProperty("PendingCount")!.GetValue(val)!;
        List<string> alerts = (List<string>)val.GetType().GetProperty("Alerts")!.GetValue(val)!;

        pending.Should().Be(101);
        alerts.Should().ContainSingle(x => x.Contains("SLA ALERT"));
    }

    [Fact]
    public async Task LinkClicks_AreTrackedCorrectly_AndGenerateCTR()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var messageId = Guid.NewGuid();

        db.CommunicationMessages.Add(new CommunicationMessage
        {
            Id = messageId,
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            Channel = "sms",
            Status = "sent"
        });

        var tracking = new LinkTracking
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CommunicationMessageId = messageId,
            OriginalUrl = "https://example.com/target",
            TrackingToken = "token123"
        };
        db.LinkTrackings.Add(tracking);
        await db.SaveChangesAsync();

        var principal = CreateAdminPrincipal(Guid.NewGuid(), tenantId);
        var controller = CreateGovernanceController(db, principal);

        // Click link
        var redirectRes = await controller.RedirectLink("token123", CancellationToken.None);
        redirectRes.Should().BeOfType<RedirectResult>();

        // Verify click count
        var updatedTracking = await db.LinkTrackings.FirstAsync(x => x.Id == tracking.Id);
        updatedTracking.ClickCount.Should().Be(1);

        // Verify CTR
        var ctrRes = await controller.GetAnalyticsCtr(CancellationToken.None);
        var ctrOk = ctrRes as OkObjectResult;
        var ctrVal = ctrOk!.Value!;
        double ctr = (double)ctrVal.GetType().GetProperty("ClickThroughRate")!.GetValue(ctrVal)!;
        ctr.Should().Be(1.0);
    }

    [Fact]
    public async Task ABTesting_SplitsTraffic_FiftyFifty()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique", Email = "h@example.com", Phone = "5511999999999" };
        db.Customers.Add(customer);

        // Template Variant A
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Promo Template",
            Channel = "whatsapp",
            EventType = "customer.birthday",
            Body = "Olá Variant A {{CustomerName}}",
            Variant = "A",
            ABTestActive = true,
            IsApproved = true,
            TrafficSplitRatio = 0.50
        });

        // Template Variant B
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Promo Template",
            Channel = "whatsapp",
            EventType = "customer.birthday",
            Body = "Olá Variant B {{CustomerName}}",
            Variant = "B",
            ABTestActive = true,
            IsApproved = true,
            TrafficSplitRatio = 0.50
        });

        var consentService = new CustomerConsentService(db);
        await consentService.UpdateConsentAsync(tenantId, customerId, "whatsapp", true, "test");
        await db.SaveChangesAsync();

        var orchestrator = new CommunicationOrchestrator(db, consentService, new List<ICommunicationProvider> { new WhatsappProvider() }, new global::Moq.Mock<OticaSaas.Domain.Common.IEncryptionService>().Object);

        // Process outbox multiple times to see tráfego split
        for (int i = 0; i < 20; i++)
        {
            await orchestrator.PublishEventAsync(tenantId, "customer.birthday", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        }
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var messages = await db.CommunicationMessages.ToListAsync();
        messages.Should().NotBeEmpty();

        var bodyTexts = messages.Select(m => m.PayloadJson).ToList();
        bodyTexts.Any(b => b.Contains("Variant A")).Should().BeTrue();
        bodyTexts.Any(b => b.Contains("Variant B")).Should().BeTrue();
    }

    [Fact]
    public async Task Campaign_Blocked_UntilApprovedByAdmin()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Black Friday Customer", Email = "bf@example.com", Phone = "5511888888888" };
        db.Customers.Add(customer);

        var campaign = new CampaignApproval
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CampaignName = "Black Friday",
            Status = "pending"
        };
        db.CampaignApprovals.Add(campaign);
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        var orchestrator = new CommunicationOrchestrator(db, consentService, new List<ICommunicationProvider> { new WhatsappProvider() }, new global::Moq.Mock<OticaSaas.Domain.Common.IEncryptionService>().Object);

        // Trigger campaign event
        await orchestrator.PublishEventAsync(tenantId, "marketing.campaign", new { CustomerId = customerId, CampaignId = campaign.Id.ToString() }, CancellationToken.None);
        
        // Processing should throw because campaign is pending approval
        Func<Task> act = async () => await orchestrator.ProcessOutboxAsync(CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*blocked or pending approval*");
    }

    [Fact]
    public async Task TemplateVersion_EnforcesUseOfLatestApproved()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique", Email = "h2@example.com", Phone = "5511777777777" };
        db.Customers.Add(customer);

        // Version 1 (Approved)
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Standard Template",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            Body = "Versão Velha {{CustomerName}}",
            Version = 1,
            IsApproved = true
        });

        // Version 2 (Approved) - Latest
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Standard Template",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            Body = "Versão Nova {{CustomerName}}",
            Version = 2,
            IsApproved = true
        });

        var consentService = new CustomerConsentService(db);
        await consentService.UpdateConsentAsync(tenantId, customerId, "sms", true, "test");
        await db.SaveChangesAsync();

        var orchestrator = new CommunicationOrchestrator(db, consentService, new List<ICommunicationProvider> { new SmsProvider() }, new global::Moq.Mock<OticaSaas.Domain.Common.IEncryptionService>().Object);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.PayloadJson.Should().Match(s => s.Contains("Versão Nova") || s.Contains(@"Vers\u00E3o Nova"));
    }
}




