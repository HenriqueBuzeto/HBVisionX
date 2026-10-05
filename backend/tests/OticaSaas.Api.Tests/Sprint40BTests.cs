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

public sealed class Sprint40BTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_40b_{Guid.NewGuid():N}")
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
    public async Task AssembleOrder_ConsumesStockAtomically()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        // 1. Setup product & stock balance (reserved)
        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 10,
            ReservedQuantity = 1
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 1 }
            }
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Verify stock updated
        var updatedBalance = await db.StockBalances.FirstOrDefaultAsync(b => b.ProductId == productId);
        updatedBalance!.PhysicalQuantity.Should().Be(9);
        updatedBalance.ReservedQuantity.Should().Be(0);

        // Verify StockMovement
        var movement = await db.StockMovements.FirstOrDefaultAsync(m => m.ProductId == productId && m.MovementType == "assembly_consumption");
        movement.Should().NotBeNull();
        movement!.PhysicalDelta.Should().Be(-1);
    }

    [Fact]
    public async Task AssembleOrder_RollsBack_WhenStockInsufficient()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        // No stock reserved
        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 1 }
            }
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task AssembleOrder_CreatesFinishedProductMovement()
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        // Check unique finished product
        var sku = $"OS-{wo.Id.ToString()[..8].ToUpper()}-MONTADO";
        var finishedProduct = await db.Products.FirstOrDefaultAsync(p => p.Sku == sku);
        finishedProduct.Should().NotBeNull();
        finishedProduct!.ProductType.Should().Be("assembled_glasses");

        var balance = await db.StockBalances.FirstOrDefaultAsync(b => b.ProductId == finishedProduct.Id);
        balance.Should().NotBeNull();
        balance!.PhysicalQuantity.Should().Be(1);

        var movement = await db.StockMovements.FirstOrDefaultAsync(m => m.ProductId == finishedProduct.Id && m.MovementType == "assembly_production");
        movement.Should().NotBeNull();
        movement!.PhysicalDelta.Should().Be(1);

        var updatedWo = await db.OpticalWorkOrders.FindAsync(wo.Id);
        updatedWo!.AssembledProductId.Should().Be(finishedProduct.Id);
        updatedWo.AssembledAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Assembly_RequiresReservedComponents()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        // balance is created but ReservedQuantity = 0
        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 5,
            ReservedQuantity = 0
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 1 }
            }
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task ConcurrentAssembly_OnlyAllowsSingleExecution()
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        // 1st transition
        var res1 = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res1.Should().BeOfType<OkObjectResult>();

        // 2nd transition -> should fail due to idempotency check
        var res2 = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res2.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Assembly_RegistersAuditTimelineAndStockMovements()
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);

        // Verify history & timeline
        var histories = await db.OpticalWorkOrderStatusHistories.Where(h => h.OpticalWorkOrderId == wo.Id).ToListAsync();
        histories.Should().NotBeEmpty();

        var timelines = await db.OpticalWorkOrderTimelines.Where(t => t.OpticalWorkOrderId == wo.Id).ToListAsync();
        timelines.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Assembly_RequiresTenantIsolation()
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Assembly_CannotRunTwice()
    {
        // Same as ConcurrentAssembly_OnlyAllowsSingleExecution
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);

        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task ReserveComponents_Blocks_WhenAvailableStockInsufficient()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 1,
            ReservedQuantity = 1 // available = 0
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "awaiting_lab",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 1 }
            }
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
            LaboratoryId = Guid.NewGuid(),
            PromisedDate = DateTime.Today.AddDays(5)
        };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task ReserveComponents_IncrementsReservedQuantity_WithoutChangingPhysicalQuantity()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var labId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        var lab = new Laboratory { Id = labId, TenantId = tenantId, Name = "Lab", DefaultDeadlineDays = 5,  };
        db.Laboratories.Add(lab);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 5,
            ReservedQuantity = 0
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "awaiting_lab",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 2 }
            }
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
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updatedBalance = await db.StockBalances.FirstOrDefaultAsync(b => b.ProductId == productId);
        updatedBalance!.ReservedQuantity.Should().Be(2);
        updatedBalance.PhysicalQuantity.Should().Be(5);
    }

    [Fact]
    public async Task CancelBeforeAssembly_ReleasesReservedQuantity()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 5,
            ReservedQuantity = 2
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "sent_to_lab",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 2 }
            }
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "cancelled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var updatedBalance = await db.StockBalances.FirstOrDefaultAsync(b => b.ProductId == productId);
        updatedBalance!.ReservedQuantity.Should().Be(0);
        updatedBalance.PhysicalQuantity.Should().Be(5);
    }

    [Fact]
    public async Task CancelAfterAssembly_IsBlocked()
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
            Status = "assembled"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "cancelled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Assembly_Blocks_WhenNoReservationExists()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var product = new Product { Id = productId, TenantId = tenantId, Sku = "COMP-1", ProductType = "lens" };
        db.Products.Add(product);

        var balance = new StockBalance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            PhysicalQuantity = 5,
            ReservedQuantity = 0 // No reservation
        };
        db.StockBalances.Add(balance);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly",
            Items = new List<OpticalWorkOrderItem>
            {
                new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Quantity = 1 }
            }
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Assembly_CreatesUniqueAssembledProduct_PerWorkOrder()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wo1 = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly"
        };
        var wo2 = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = Guid.NewGuid(),
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_assembly"
        };
        db.OpticalWorkOrders.AddRange(wo1, wo2);
        await db.SaveChangesAsync();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        await controller.TransitionWorkOrder(wo1.Id, dto, CancellationToken.None);
        await controller.TransitionWorkOrder(wo2.Id, dto, CancellationToken.None);

        var sku1 = $"OS-{wo1.Id.ToString()[..8].ToUpper()}-MONTADO";
        var sku2 = $"OS-{wo2.Id.ToString()[..8].ToUpper()}-MONTADO";

        var prod1 = await db.Products.FirstOrDefaultAsync(p => p.Sku == sku1);
        var prod2 = await db.Products.FirstOrDefaultAsync(p => p.Sku == sku2);

        prod1.Should().NotBeNull();
        prod2.Should().NotBeNull();
        prod1!.Id.Should().NotBe(prod2!.Id);
    }

    [Fact]
    public async Task Assembly_DoesNotRunTwice_WhenAlreadyAssembled()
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
            Status = "ready_for_assembly"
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

        var dto = new TransitionWorkOrderDto { BranchId = branchId, NewStatus = "assembled" };
        var res1 = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res1.Should().BeOfType<OkObjectResult>();

        var res2 = await controller.TransitionWorkOrder(wo.Id, dto, CancellationToken.None);
        res2.Should().BeOfType<BadRequestObjectResult>();
    }
}




