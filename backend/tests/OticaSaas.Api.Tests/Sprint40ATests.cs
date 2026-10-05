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
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint40ATests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_40a_{Guid.NewGuid():N}")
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

    [Fact]
    public async Task ChangeStatus_RejectsInvalidTransition()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "draft"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        // 1. Try draft -> in_production (invalid)
        var dtoInvalid = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "in_production"
        };
        var res1 = await controller.TransitionWorkOrder(wo.Id, dtoInvalid, CancellationToken.None);
        res1.Should().BeOfType<BadRequestObjectResult>();

        // 2. Try draft -> awaiting_approval (valid)
        var dtoValid = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "awaiting_approval"
        };
        var res2 = await controller.TransitionWorkOrder(wo.Id, dtoValid, CancellationToken.None);
        res2.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("awaiting_approval");
    }

    [Fact]
    public async Task SendToLab_StartsSla()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var labId = Guid.NewGuid();

        // Setup Laboratory
        var lab = new Laboratory
        {
            Id = labId,
            TenantId = tenantId,
            Name = "Laboratorio Central S/A",
            DefaultDeadlineDays = 4,
            
        };
        db.Laboratories.Add(lab);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "awaiting_lab"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "sent_to_lab",
            LaboratoryId = labId,
            PromisedDate = DateTime.Today.AddDays(5)
        };

        var result = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("sent_to_lab");
        updated.SentToLabAt.Should().NotBeNull();
        updated.LaboratoryId.Should().Be(labId);
        updated.ExpectedDeliveryDate.Should().Be(updated.SentToLabAt!.Value.Date.AddDays(4));
        updated.PromisedDate.Should().Be(dto.PromisedDate);
    }

    [Fact]
    public async Task ReceiveFromLab_StopsPartialSla()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "in_production",
            SentToLabAt = DateTimeOffset.UtcNow.AddDays(-2),
            LaboratoryId = Guid.NewGuid()
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "received_from_lab"
        };

        var result = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        var updated = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updated!.Status.Should().Be("received_from_lab");
        updated.ReceivedFromLabAt.Should().NotBeNull();
    }

    [Fact]
    public async Task WorkOrderTimeline_RegistersEveryTransition()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        // 1. Create WO (should register initial timeline & history)
        var dtoCreate = new CreateWorkOrderDto
        {
            BranchId = branchId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Notes = "Test OS"
        };
        var res1 = await controller.CreateWorkOrder(dtoCreate, CancellationToken.None);
        var wo = (res1 as OkObjectResult)!.Value as OpticalWorkOrder;

        // 2. Transition draft -> awaiting_approval
        var dtoTransition = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "awaiting_approval",
            Reason = "Enviando para validação da gerência",
            MetadataJson = "{\"origin\":\"test\"}"
        };
        await controller.TransitionWorkOrder(wo!.Id, dtoTransition, CancellationToken.None);

        // Verify Status History
        var histories = await db.OpticalWorkOrderStatusHistories.Where(h => h.OpticalWorkOrderId == wo.Id).ToListAsync();
        histories.Should().HaveCount(2);
        histories[0].NewStatus.Should().Be("draft");
        histories[1].PreviousStatus.Should().Be("draft");
        histories[1].NewStatus.Should().Be("awaiting_approval");
        histories[1].Reason.Should().Be("Enviando para validação da gerência");

        // Verify Timeline
        var timelines = await db.OpticalWorkOrderTimelines.Where(t => t.OpticalWorkOrderId == wo.Id).OrderBy(t => t.CreatedAt).ToListAsync();
        timelines.Should().HaveCount(2);
        timelines[0].EventType.Should().Be("status_changed");
        timelines[0].NewStatus.Should().Be("draft");
        timelines[1].EventType.Should().Be("status_changed");
        timelines[1].NewStatus.Should().Be("awaiting_approval");
        timelines[1].MetadataJson.Should().Be("{\"origin\":\"test\"}");
    }

    [Fact]
    public async Task WorkOrder_RequiresTenantIsolation()
    {
        using var db = CreateContext();
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId1,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "draft"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId2) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId2.ToString();

        // Try to transition from tenant2 -> should NotFound
        var dto = new TransitionWorkOrderDto
        {
            BranchId = branchId,
            NewStatus = "awaiting_approval"
        };
        var result = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        result.Should().BeOfType<NotFoundResult>();
    }
}




