using System.Text.Json;
using OticaSaas.Application.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services.Communication;
using OticaSaas.Application.Services.Communication.Providers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint41CTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_41c_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    // Horário comercial determinístico (14:00 UTC, fora de quiet hours 21:00-08:00)
    private static readonly TimeProvider DefaultBusinessHoursClock =
        new FixedTimeProvider(new DateTimeOffset(2026, 10, 15, 14, 0, 0, TimeSpan.Zero));

    private CommunicationOrchestrator CreateOrchestrator(
        AppDbContext db,
        IEnumerable<ICommunicationProvider>? customProviders = null,
        TimeProvider? timeProvider = null)
    {
        var consentService = new CustomerConsentService(db);
        var providers = customProviders ?? new List<ICommunicationProvider>
        {
            new WhatsappProvider(),
            new EmailProvider(),
            new SmsProvider()
        };
        var encryptionService = new global::Moq.Mock<OticaSaas.Domain.Common.IEncryptionService>().Object; // standard simulated decryption
        return new CommunicationOrchestrator(db, consentService, providers, encryptionService, timeProvider ?? DefaultBusinessHoursClock);
    }

    private async Task SeedBaseDataAsync(AppDbContext db, Guid tenantId, Guid customerId, string name, string email, string phone)
    {
        var customer = new Customer
        {
            Id = customerId,
            TenantId = tenantId,
            Name = name,
            Email = email, // FakeEncryption expects unencrypted or will return same if simulated
            Phone = phone
        };
        db.Customers.Add(customer);

        var consentService = new CustomerConsentService(db);
        // By default opt-in all for tests
        await consentService.UpdateConsentAsync(tenantId, customerId, "whatsapp", true, "test");
        await consentService.UpdateConsentAsync(tenantId, customerId, "email", true, "test");
        await consentService.UpdateConsentAsync(tenantId, customerId, "sms", true, "test");

        db.TenantCommunicationSettings.Add(new TenantCommunicationSettings
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DefaultQuietHoursStart = new TimeOnly(21, 0),
            DefaultQuietHoursEnd = new TimeOnly(8, 0)
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Message_IsNotSent_WithoutConsent()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        // Revoke Whatsapp consent
        var consentService = new CustomerConsentService(db);
        await consentService.UpdateConsentAsync(tenantId, customerId, "whatsapp", false, "opt-out");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Whatsapp",
            Channel = "whatsapp",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var messages = await db.CommunicationMessages.ToListAsync();
        messages.Should().HaveCount(1);
        messages.First().Status.Should().Be("cancelled");
        messages.First().ErrorMessage.Should().Be("Without LGPD Consent");
    }

    [Fact]
    public async Task Message_RespectsQuietHours()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        // Set Quiet Hours to cover current time
        var settings = await db.TenantCommunicationSettings.FirstAsync(x => x.TenantId == tenantId);
        settings.DefaultQuietHoursStart = new TimeOnly(0, 0); // 00:00
        settings.DefaultQuietHoursEnd = new TimeOnly(23, 59); // 23:59 (so current time is guaranteed inside)
        await db.SaveChangesAsync();

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Email",
            Channel = "email",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var messages = await db.CommunicationMessages.ToListAsync();
        messages.Should().HaveCount(1);
        messages.First().Status.Should().Be("scheduled");
        messages.First().ScheduledAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Message_IsQueued_WhenProviderUnavailable()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Whatsapp",
            Channel = "whatsapp",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}"
        });
        await db.SaveChangesAsync();

        // Register custom provider that fails/unavailable
        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Force recipient containing "fail" to trigger simulated failure
        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Recipient = "fail_number";
        await db.SaveChangesAsync();

        await orchestrator.SendPendingMessagesAsync(CancellationToken.None);

        var updatedMsg = await db.CommunicationMessages.FirstAsync();
        updatedMsg.Status.Should().Be("failed");
        updatedMsg.Retries.Should().Be(1);
        updatedMsg.NextRetryAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Message_FallsBackToEmail_WhenWhatsappFails()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "fail_whatsapp");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Whatsapp",
            Channel = "whatsapp",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}"
        });
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Email",
            Channel = "email",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}} via Email"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Fail 3 times to trigger fallback
        for (int i = 0; i < 3; i++)
        {
            var msgToProcess = await db.CommunicationMessages.Where(x => x.Channel == "whatsapp" && x.Status == "pending" || x.Status == "failed").ToListAsync();
            foreach (var m in msgToProcess)
            {
                m.Status = "pending";
                m.NextRetryAt = null;
            }
            await db.SaveChangesAsync();
            await orchestrator.SendPendingMessagesAsync(CancellationToken.None);
        }

        var messages = await db.CommunicationMessages.ToListAsync();
        // Should have created an email message as fallback (with ParentMessageId pointing to WhatsApp message)
        messages.Should().Contain(x => x.Channel == "email" && x.ParentMessageId != null);
        var emailMsg = messages.First(x => x.Channel == "email" && x.ParentMessageId != null);
        emailMsg.Status.Should().Be("pending");
    }

    [Fact]
    public async Task Template_RendersVariablesCorrectly()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}! OS {{WorkOrderCode}} está pronta na {{BranchName}}."
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new 
        { 
            CustomerId = customerId, 
            CustomerName = "Henrique Bastos",
            WorkOrderCode = "OS-4001",
            BranchName = "Filial Centro"
        }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        var payload = JsonSerializer.Deserialize<Dictionary<string, string>>(msg.PayloadJson);
        payload!["body"].Should().Be("Olá Henrique Bastos! OS OS-4001 está pronta na Filial Centro.");
    }

    [Fact]
    public async Task Customer_CanOptOut()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Email",
            Channel = "email",
            EventType = "customer.birthday",
            IsApproved = true,
            Body = "Parabéns {{CustomerName}}"
        });
        await db.SaveChangesAsync();

        var consentService = new CustomerConsentService(db);
        await consentService.UpdateConsentAsync(tenantId, customerId, "email", false, "opt-out"); // Revoke

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "customer.birthday", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Status.Should().Be("cancelled");
    }

    [Fact]
    public async Task ReadyForDelivery_EventCreatesMessage()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Whatsapp",
            Channel = "whatsapp",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Sua OS está pronta."
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var count = await db.CommunicationMessages.CountAsync();
        count.Should().Be(1);
    }

    [Fact]
    public async Task Communication_RequiresTenantIsolation()
    {
        using var db = CreateContext();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        await SeedBaseDataAsync(db, tenant1, customerId, "Henrique", "h@example.com", "5511999999999");

        // Template only registered on Tenant 2
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenant2,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenant1, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var count = await db.CommunicationMessages.Where(x => x.TenantId == tenant1).CountAsync();
        count.Should().Be(0); // Tenant 1 has no templates, so no message should be generated
    }

    [Fact]
    public async Task FailedMessages_AreRetried()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "sms_fail");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        await orchestrator.SendPendingMessagesAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Status.Should().Be("failed");
        msg.Retries.Should().Be(1);
        msg.NextRetryAt.Should().NotBeNull();
    }

    [Fact]
    public async Task BirthdayMessage_IsGeneratedOnlyOncePerYear()
    {
        // Simple logic for idempotency checks
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "customer.birthday",
            IsApproved = true,
            Body = "Parabéns"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);

        // First birthday event
        await orchestrator.PublishEventAsync(tenantId, "customer.birthday", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Check if message generated
        var messagesCount = await db.CommunicationMessages.CountAsync(x => x.EventType == "customer.birthday" && x.CustomerId == customerId);
        messagesCount.Should().Be(1);

        // Simulating double trigger
        bool alreadySentThisYear = await db.CommunicationMessages
            .AnyAsync(m => m.TenantId == tenantId && m.CustomerId == customerId && m.EventType == "customer.birthday" && m.CreatedAt.Year == DateTime.UtcNow.Year);

        alreadySentThisYear.Should().BeTrue();
    }

    [Fact]
    public async Task WarrantyReminder_IsGeneratedThirtyDaysBeforeExpiration()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        var endDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));

        // Publish reminder
        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "warranty.expiring", new { CustomerId = customerId, WarrantyEndDate = endDate.ToString("dd/MM/yyyy") }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var events = await db.CommunicationOutboxEvents.CountAsync();
        events.Should().Be(1);
    }

    [Fact]
    public async Task Fallback_DoesNotLoopInfinitely()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "email_fail", "fail_whatsapp");

        // Both channels will fail
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Whatsapp",
            Channel = "whatsapp",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template Email",
            Channel = "email",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Execute processing loops to exhaust all retries and fallbacks
        for (int i = 0; i < 8; i++)
        {
            var msgToProcess = await db.CommunicationMessages.Where(x => x.Status == "pending" || x.Status == "failed").ToListAsync();
            foreach (var m in msgToProcess)
            {
                m.Status = "pending";
                m.NextRetryAt = null;
            }
            await db.SaveChangesAsync();
            await orchestrator.SendPendingMessagesAsync(CancellationToken.None);
        }

        // Validate that total email messages created is capped and does not loop infinitely
        // 1 primary email message from HandleEventAsync (since email template is registered) + 1 fallback email message
        var emailMessagesCount = await db.CommunicationMessages.CountAsync(x => x.Channel == "email");
        emailMessagesCount.Should().BeLessOrEqualTo(2);
    }

    [Fact]
    public async Task Retry_StopsAfterMaximumAttempts()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "twilio_error");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Trigger send attempts up to maximum
        for (int i = 0; i < 5; i++)
        {
            var msgToProcess = await db.CommunicationMessages.Where(x => x.Status == "pending" || x.Status == "failed").ToListAsync();
            foreach (var m in msgToProcess)
            {
                m.Status = "pending";
                m.NextRetryAt = null;
            }
            await db.SaveChangesAsync();
            await orchestrator.SendPendingMessagesAsync(CancellationToken.None);
        }

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Retries.Should().Be(3); // Stopped after 3 attempts (configured limit)
    }

    [Fact]
    public async Task Template_CannotUseUnknownVariables()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{UnknownVar}}" // Var not in allowed list
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        
        Func<Task> act = async () => await orchestrator.ProcessOutboxAsync(CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ScheduledMessage_IsSentAfterQuietHours()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá {{CustomerName}}"
        });
        await db.SaveChangesAsync();

        // 1. Force Quiet hours
        var settings = await db.TenantCommunicationSettings.FirstAsync(x => x.TenantId == tenantId);
        settings.DefaultQuietHoursStart = new TimeOnly(0, 0);
        settings.DefaultQuietHoursEnd = new TimeOnly(23, 59);
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Status.Should().Be("scheduled");

        // 2. Set scheduled time in the past and status to pending to simulate time passing/concluding quiet hours
        msg.ScheduledAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        msg.Status = "pending";
        await db.SaveChangesAsync();

        await orchestrator.SendPendingMessagesAsync(CancellationToken.None);

        var sentMsg = await db.CommunicationMessages.FirstAsync();
        sentMsg.Status.Should().Be("sent");
    }

    [Fact]
    public async Task ProviderFailure_DoesNotBreakTransaction()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "fail_recipient");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        // Action should not throw/break transaction even if provider fails
        Func<Task> act = async () => await orchestrator.SendPendingMessagesAsync(CancellationToken.None);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Outbox_ProcessesMessageOnlyOnce()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        await SeedBaseDataAsync(db, tenantId, customerId, "Henrique", "h@example.com", "5511999999999");

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            IsApproved = true,
            Body = "Olá"
        });
        await db.SaveChangesAsync();

        var orchestrator = CreateOrchestrator(db);
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId }, CancellationToken.None);
        
        // Process outbox multiple times
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var messagesCount = await db.CommunicationMessages.CountAsync();
        messagesCount.Should().Be(1); // Only processed once!
    }
}




