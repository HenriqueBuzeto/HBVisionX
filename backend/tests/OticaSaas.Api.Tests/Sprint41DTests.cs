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
using OticaSaas.Api.Common;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services.Communication;
using OticaSaas.Application.Services.Communication.Providers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint41DTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_41d_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private CustomerMobileController CreateMobileController(AppDbContext db, ClaimsPrincipal principal)
    {
        var controller = new CustomerMobileController(db);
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

    private ClaimsPrincipal CreateAdminPrincipal(Guid userId, Guid tenantId, string email)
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
    public async Task Appointment_CanBeScheduled_WithValidData()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Branch A", MaxAppointmentsPerSlot = 2 });
        db.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique" });
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var request = new CreateAppointmentRequest
        {
            BranchId = branchId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(2),
            AppointmentType = "exam",
            DurationMinutes = 30
        };

        var res = await controller.CreateAppointment(request, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var appointment = okRes!.Value as CustomerAppointment;
        appointment.Should().NotBeNull();
        appointment!.Status.Should().Be("scheduled");
    }

    [Fact]
    public async Task Appointment_CannotOverlap_WithExistingSlot_OrRespectsBranchCapacity()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var otherCustomer = Guid.NewGuid();

        db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Branch A", MaxAppointmentsPerSlot = 1 });
        db.Customers.Add(new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique" });
        await db.SaveChangesAsync();

        var scheduledTime = DateTimeOffset.UtcNow.AddDays(2);

        // Seed 1 appointment to consume slot capacity (limit = 1)
        db.CustomerAppointments.Add(new CustomerAppointment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = otherCustomer,
            BranchId = branchId,
            ScheduledAt = scheduledTime,
            Status = "scheduled"
        });
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var request = new CreateAppointmentRequest
        {
            BranchId = branchId,
            ScheduledAt = scheduledTime,
            AppointmentType = "exam"
        };

        var res = await controller.CreateAppointment(request, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Customer_CanCancelOwnAppointment()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var appointment = new CustomerAppointment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            BranchId = Guid.NewGuid(),
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(2),
            Status = "scheduled"
        };
        db.CustomerAppointments.Add(appointment);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var res = await controller.CancelAppointment(appointment.Id, new CancelAppointmentRequest { Reason = "Desisti" }, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updated = await db.CustomerAppointments.FirstAsync(x => x.Id == appointment.Id);
        updated.Status.Should().Be("cancelled");
        updated.CancelledByCustomerId.Should().Be(customerId);
    }

    [Fact]
    public async Task PushSubscription_CanBeRegisteredAndRevoked()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var account = new CustomerPortalAccount { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, Email = "c@example.com" };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        // Register
        var registerRes = await controller.RegisterPushSubscription(new PushSubscriptionRequest
        {
            Endpoint = "https://fcm.googleapis.com/fcm/send/token123",
            P256dh = "key",
            Auth = "auth",
            DeviceType = "mobile"
        }, CancellationToken.None);
        registerRes.Should().BeOfType<OkObjectResult>();

        var okRes = registerRes as OkObjectResult;
        var sub = okRes!.Value as PushSubscription;
        sub.Should().NotBeNull();

        // Revoke/Delete
        var deleteRes = await controller.DeletePushSubscription(sub!.Id, CancellationToken.None);
        deleteRes.Should().BeOfType<OkObjectResult>();

        var updatedSub = await db.PushSubscriptions.FirstAsync(x => x.Id == sub.Id);
        updatedSub.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Customer_CannotAccessOtherCustomerSupportChat()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();

        var conversation = new CustomerSupportConversation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerB,
            LastMessageAt = DateTimeOffset.UtcNow
        };
        db.CustomerSupportConversations.Add(conversation);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerA, tenantId, "a@example.com");
        var controller = CreateMobileController(db, principal);

        var res = await controller.GetConversationDetails(conversation.Id, CancellationToken.None);
        res.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task Customer_PersonalQrCode_ResolvesSuccessfully()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos" };
        db.Customers.Add(customer);

        var account = new CustomerPortalAccount { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, Email = "c@example.com" };
        db.CustomerPortalAccounts.Add(account);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        // Get QR
        var qrRes = await controller.GetQrCode(CancellationToken.None);
        var qrOk = qrRes as OkObjectResult;
        var qrCodeProp = qrOk!.Value!.GetType().GetProperty("QrCode")?.GetValue(qrOk.Value)?.ToString();
        string qrCode = qrCodeProp!;

        qrCode.Should().StartWith("CUST-");

        // Resolve QR (Admin)
        var adminPrincipal = CreateAdminPrincipal(Guid.NewGuid(), tenantId, "admin@example.com");
        var adminController = CreateMobileController(db, adminPrincipal);

        var resolveRes = await adminController.ResolveQrCode(new ResolveQrRequest { QrCode = qrCode }, CancellationToken.None);
        resolveRes.Should().BeOfType<OkObjectResult>();

        var resolveOk = resolveRes as OkObjectResult;
        var nameProp = resolveOk!.Value!.GetType().GetProperty("Name")?.GetValue(resolveOk.Value)?.ToString();
        string resolvedName = nameProp!;
        resolvedName.Should().Be("Henrique Bastos");
    }

    [Fact]
    public async Task Appointment_CannotBeScheduledInPast()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var request = new CreateAppointmentRequest
        {
            BranchId = Guid.NewGuid(),
            ScheduledAt = DateTimeOffset.UtcNow.AddHours(-1), // Past
            AppointmentType = "exam"
        };

        var res = await controller.CreateAppointment(request, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Appointment_RescheduleRespectsMinimumHours()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Branch A", MinRescheduleHours = 24 });
        await db.SaveChangesAsync();

        var appointment = new CustomerAppointment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            BranchId = branchId,
            ScheduledAt = DateTimeOffset.UtcNow.AddHours(20), // Less than 24 hours
            Status = "scheduled"
        };
        db.CustomerAppointments.Add(appointment);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var res = await controller.RescheduleAppointment(appointment.Id, new RescheduleAppointmentRequest { NewScheduledAt = DateTimeOffset.UtcNow.AddDays(3) }, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
        var badRes = res as BadRequestObjectResult;
        badRes!.Value.Should().Be("Horário limite para reagendamento expirou.");
    }

    [Fact]
    public async Task SupportConversation_CannotBeAccessedAcrossTenants()
    {
        using var db = CreateContext();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var conversation = new CustomerSupportConversation
        {
            Id = Guid.NewGuid(),
            TenantId = tenant2, // belongs to Tenant 2
            CustomerId = customerId,
            LastMessageAt = DateTimeOffset.UtcNow
        };
        db.CustomerSupportConversations.Add(conversation);
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerId, tenant1, "c@example.com"); // Tenant 1
        var controller = CreateMobileController(db, principal);

        var res = await controller.GetConversationDetails(conversation.Id, CancellationToken.None);
        res.Should().BeOfType<NotFoundObjectResult>(); // Isolated by TenantId query filter in controller
    }

    [Fact]
    public async Task PushSubscription_InvalidEndpointIsIgnored()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var principal = CreateCustomerPrincipal(customerId, tenantId, "c@example.com");
        var controller = CreateMobileController(db, principal);

        var res = await controller.RegisterPushSubscription(new PushSubscriptionRequest { Endpoint = "" }, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task QrCode_CannotEnumerateCustomers()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();

        var adminPrincipal = CreateAdminPrincipal(Guid.NewGuid(), tenantId, "admin@example.com");
        var adminController = CreateMobileController(db, adminPrincipal);

        var res = await adminController.ResolveQrCode(new ResolveQrRequest { QrCode = "CUST-NONEXISTENT" }, CancellationToken.None);
        res.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task Customer_CanScheduleForDependent()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerResponsible = Guid.NewGuid();
        var customerDependent = Guid.NewGuid();

        db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Branch A", MaxAppointmentsPerSlot = 2 });
        db.Customers.Add(new Customer { Id = customerResponsible, TenantId = tenantId, Name = "Resp" });
        db.Customers.Add(new Customer { Id = customerDependent, TenantId = tenantId, Name = "Dep" });
        db.CustomerDependents.Add(new CustomerDependent { Id = Guid.NewGuid(), TenantId = tenantId, ResponsibleCustomerId = customerResponsible, DependentCustomerId = customerDependent });
        await db.SaveChangesAsync();

        var principal = CreateCustomerPrincipal(customerResponsible, tenantId, "resp@example.com");
        var controller = CreateMobileController(db, principal);

        var request = new CreateAppointmentRequest
        {
            CustomerId = customerDependent,
            BranchId = branchId,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(2),
            AppointmentType = "exam"
        };

        var res = await controller.CreateAppointment(request, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var appointment = okRes!.Value as CustomerAppointment;
        appointment.Should().NotBeNull();
        appointment!.CustomerId.Should().Be(customerDependent);
    }

    [Fact]
    public async Task PushNotification_RespectsConsentAndQuietHours()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique", Email = "h@example.com", Phone = "5511999999999" };
        db.Customers.Add(customer);

        // Turn off sms push/consent or set Quiet hours
        db.TenantCommunicationSettings.Add(new TenantCommunicationSettings
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DefaultQuietHoursStart = new TimeOnly(0, 0),
            DefaultQuietHoursEnd = new TimeOnly(23, 59)
        });

        db.CommunicationTemplates.Add(new CommunicationTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Template SMS",
            Channel = "sms",
            EventType = "workorder.ready_for_delivery",
            Body = "Olá {{CustomerName}}"
        });

        var consentService = new CustomerConsentService(db);
        await consentService.UpdateConsentAsync(tenantId, customerId, "sms", true, "test");
        await db.SaveChangesAsync();

        var providers = new List<ICommunicationProvider> { new SmsProvider() };
        var orchestrator = new CommunicationOrchestrator(db, consentService, providers, new global::Moq.Mock<OticaSaas.Domain.Common.IEncryptionService>().Object);

        // Publish event
        await orchestrator.PublishEventAsync(tenantId, "workorder.ready_for_delivery", new { CustomerId = customerId, CustomerName = "Henrique" }, CancellationToken.None);
        await orchestrator.ProcessOutboxAsync(CancellationToken.None);

        var msg = await db.CommunicationMessages.FirstAsync();
        msg.Status.Should().Be("scheduled"); // Enqueued but delayed because of quiet hours!
    }
}




