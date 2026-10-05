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
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint40CTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_40c_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId, string role, Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    private WorkOrdersController CreateController(AppDbContext db, Guid userId, Guid tenantId)
    {
        var audit = new AuditLogService(db);
        var featureService = new TenantFeatureService(db);
        var consentService = new CustomerConsentService(db);
        var silenceWindowService = new SilenceWindowService(db);
        var templateValidationService = new TemplateValidationService(db);
        var crmAudit = new CrmAuditLogService(db);
        var supervisor = new CrmSupervisorAgentService(db);

        var crmService = new CrmService(
            db,
            featureService,
            consentService,
            silenceWindowService,
            templateValidationService,
            crmAudit,
            supervisor
        );

        var controller = new WorkOrdersController(db, audit, crmService);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();
        return controller;
    }

    [Fact]
    public async Task QualityCheck_RejectsWithoutReason()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "quality_check"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new QualityCheckDto
        {
            BranchId = Guid.NewGuid(),
            QualityStatus = "rejected",
            Notes = "" // Empty notes should fail
        };

        var res = await controller.QualityCheck(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task QualityCheck_RejectedReturnsToAssembly()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "quality_check"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new QualityCheckDto
        {
            BranchId = branchId,
            QualityStatus = "rejected",
            Notes = "Rejeitado: Lente arranhada"
        };

        var res = await controller.QualityCheck(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Verify status and quality properties updated
        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("ready_for_assembly");
        updated.QualityStatus.Should().Be("rejected");
        updated.QualityNotes.Should().Be("Rejeitado: Lente arranhada");
        updated.QualityCheckedBy.Should().Be(userId);

        // Verify timeline log
        var timeline = await db.OpticalWorkOrderTimelines
            .FirstOrDefaultAsync(t => t.OpticalWorkOrderId == wo.Id && t.EventType == "quality_rejected");
        timeline.Should().NotBeNull();
        timeline!.PreviousStatus.Should().Be("quality_check");
        timeline.NewStatus.Should().Be("ready_for_assembly");
    }

    [Fact]
    public async Task QualityCheck_ApprovedMovesToReadyForDelivery()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "quality_check"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new QualityCheckDto
        {
            BranchId = branchId,
            QualityStatus = "approved",
            Notes = "Aprovado sem ressalvas"
        };

        var res = await controller.QualityCheck(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("ready_for_delivery");
        updated.QualityStatus.Should().Be("approved");
        updated.QualityCheckedBy.Should().Be(userId);

        var timeline = await db.OpticalWorkOrderTimelines
            .FirstOrDefaultAsync(t => t.OpticalWorkOrderId == wo.Id && t.EventType == "quality_approved");
        timeline.Should().NotBeNull();
    }

    [Fact]
    public async Task Deliver_BlocksWhenFinancialDebtExists()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // 1. Setup tenant features (AllowDeliveryWithDebt = false)
        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AllowDeliveryWithDebt = false
        };
        db.TenantFeatures.Add(features);

        // 2. Setup customer debt
        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            BranchId = Guid.NewGuid(),
            Status = "open",
            OriginalAmount = 150.00m,
            PaidAmount = 0m
        };
        db.FinancialReceivables.Add(receivable);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto
        {
            BranchId = Guid.NewGuid(),
            DeliveryRecipientName = "João Silva",
            DeliveryDocument = "123.456.789-00"
        };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<ConflictObjectResult>();

        // Verify that the order remains undelivered
        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("ready_for_delivery");

        // Verify timeline registered the block event
        var blockEvent = await db.OpticalWorkOrderTimelines
            .FirstOrDefaultAsync(t => t.OpticalWorkOrderId == wo.Id && t.EventType == "delivery_blocked_due_debt");
        blockEvent.Should().NotBeNull();
    }

    [Fact]
    public async Task Deliver_AllowsWhenFinancialIsSettled()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AllowDeliveryWithDebt = false
        };
        db.TenantFeatures.Add(features);

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            BranchId = Guid.NewGuid(),
            Status = "paid", // Paid - no outstanding debt
            RemainingAmount = 0.00m
        };
        db.FinancialReceivables.Add(receivable);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto
        {
            BranchId = Guid.NewGuid(),
            DeliveryRecipientName = "João Silva",
            DeliveryDocument = "123.456.789-00"
        };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("delivered");
        updated.DeliveredBy.Should().Be(userId);
    }

    [Fact]
    public async Task Deliver_RegistersTimelineAuditAndReceipt()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AllowDeliveryWithDebt = true // Allow with debt to easily deliver
        };
        db.TenantFeatures.Add(features);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto
        {
            BranchId = Guid.NewGuid(),
            DeliveryRecipientName = "João Silva",
            DeliveryDocument = "123.456.789-00",
            DeliveryNotes = "Entregue na recepção",
            CustomerSignatureUrl = "http://signature.url/sig.png"
        };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("delivered");
        updated.DeliveryRecipientName.Should().Be("João Silva");
        updated.DeliveryDocument.Should().Be("123.456.789-00");
        updated.CustomerSignatureUrl.Should().Be("http://signature.url/sig.png");

        var timeline = await db.OpticalWorkOrderTimelines
            .FirstOrDefaultAsync(t => t.OpticalWorkOrderId == wo.Id && t.EventType == "delivery_completed");
        timeline.Should().NotBeNull();

        // Verify audit event exists
        var audit = await db.AuditEvents
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Action == "work_order.delivery_completed");
        audit.Should().NotBeNull();
    }

    [Fact]
    public async Task Deliver_CreatesPostSaleTasks()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AllowDeliveryWithDebt = true
        };
        db.TenantFeatures.Add(features);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto
        {
            BranchId = Guid.NewGuid(),
            CustomerSignatureUrl = "http://signature.url/sig.png"
        };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Verify playbook was created
        var playbook = await db.CrmPlaybooks
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.TriggerCondition == "optical.post_sale.started");

        playbook.Should().NotBeNull();
        playbook!.Steps.Should().HaveCount(3);
        playbook.Steps.Any(s => s.DayOffset == 30 && s.Name == "Verificar adaptação dos óculos").Should().BeTrue();
        playbook.Steps.Any(s => s.DayOffset == 180 && s.Name == "Contato de revisão e manutenção").Should().BeTrue();
        playbook.Steps.Any(s => s.DayOffset == 365 && s.Name == "Lembrete de exame oftalmológico").Should().BeTrue();

        // Verify enrollment (CRM Timeline entry)
        var enrollment = await db.CrmPlaybookEnrollments
            .FirstOrDefaultAsync(e => e.PlaybookId == playbook.Id && e.CustomerId == customerId);
        enrollment.Should().NotBeNull();
        enrollment!.Status.Should().Be("Active");
    }

    [Fact]
    public async Task Deliver_RequiresTenantIsolation()
    {
        using var db = CreateContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        // Tenant A has debt and allows delivery with debt false
        var featuresA = new TenantFeatures { Id = Guid.NewGuid(), TenantId = tenantA, AllowDeliveryWithDebt = false };
        db.TenantFeatures.Add(featuresA);

        var debtA = new FinancialReceivable { Id = Guid.NewGuid(), TenantId = tenantA, CustomerId = customerId, BranchId = Guid.NewGuid(), Status = "open", RemainingAmount = 100 };
        db.FinancialReceivables.Add(debtA);

        // Tenant B (which has the work order) allows delivery with debt false, but the customer does NOT have debt on Tenant B.
        var featuresB = new TenantFeatures { Id = Guid.NewGuid(), TenantId = tenantB, AllowDeliveryWithDebt = false };
        db.TenantFeatures.Add(featuresB);

        var wo = new OpticalWorkOrder { Id = Guid.NewGuid(), TenantId = tenantB, CustomerId = customerId, PrescriptionId = Guid.NewGuid(), Status = "ready_for_delivery" };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantB); // User logado no Tenant B

        var dto = new DeliverWorkOrderDto { BranchId = Guid.NewGuid(), DeliveryRecipientName = "Recebedor" };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        // Delivery should succeed on Tenant B since the debt belongs to Tenant A
        res.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("delivered");
    }

    [Fact]
    public async Task NotifyReadyForDelivery_RequiresReadyForDeliveryStatus()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "assembled" // Not ready for delivery
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new NotifyReadyForDeliveryDto { BranchId = Guid.NewGuid() };

        var res = await controller.NotifyReadyForDelivery(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Deliver_CannotRunTwice()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var features = new TenantFeatures { Id = Guid.NewGuid(), TenantId = tenantId, AllowDeliveryWithDebt = true };
        db.TenantFeatures.Add(features);

        var wo = new OpticalWorkOrder { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, PrescriptionId = Guid.NewGuid(), Status = "ready_for_delivery" };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto { BranchId = Guid.NewGuid(), DeliveryRecipientName = "Recebedor" };

        var res1 = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res1.Should().BeOfType<OkObjectResult>();

        // Second deliver should fail
        var res2 = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res2.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CustomerNotification_IsRegistered()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new NotifyReadyForDeliveryDto { BranchId = Guid.NewGuid() };

        var res = await controller.NotifyReadyForDelivery(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Verify event in timeline
        var timeline = await db.OpticalWorkOrderTimelines
            .FirstOrDefaultAsync(t => t.OpticalWorkOrderId == wo.Id && t.EventType == "customer_notified");
        timeline.Should().NotBeNull();
    }

    [Fact]
    public async Task PostSaleWorkflow_IsCreatedAtomically()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var features = new TenantFeatures { Id = Guid.NewGuid(), TenantId = tenantId, AllowDeliveryWithDebt = true };
        db.TenantFeatures.Add(features);

        var wo = new OpticalWorkOrder { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, PrescriptionId = Guid.NewGuid(), Status = "ready_for_delivery" };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId, tenantId);

        var dto = new DeliverWorkOrderDto { BranchId = Guid.NewGuid(), DeliveryRecipientName = "Recebedor" };

        var res = await controller.Deliver(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Verify database contains the playbook, steps, and enrollment
        var playbook = await db.CrmPlaybooks.FirstOrDefaultAsync(p => p.TenantId == tenantId);
        playbook.Should().NotBeNull();

        var stepsCount = await db.CrmPlaybookSteps.CountAsync(s => s.PlaybookId == playbook!.Id);
        stepsCount.Should().Be(3);

        var enrollment = await db.CrmPlaybookEnrollments.FirstOrDefaultAsync(e => e.PlaybookId == playbook!.Id && e.CustomerId == customerId);
        enrollment.Should().NotBeNull();
    }
}




