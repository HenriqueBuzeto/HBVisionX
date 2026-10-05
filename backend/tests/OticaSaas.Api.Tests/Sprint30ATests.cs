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
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint30ATests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_30a_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId, string role, Guid tenantId, string permission = "")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Role, role)
        };
        if (!string.IsNullOrEmpty(permission))
        {
            claims.Add(new Claim("permission", permission));
        }
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    // 1. CreateFrame_SavesAuditLogAndDatabaseRecord_WhenValid
    [Fact]
    public async Task CreateFrame_SavesAuditLogAndDatabaseRecord_WhenValid()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new CatalogController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreateFrameDto
        {
            Product = new ProductPartDto
            {
                BranchId = branchId,
                Sku = "FRAME-SKU-001",
                Name = "Ray-Ban Aviator Classic",
                Description = "Armação de metal dourado clássico",
                Price = 500m,
                Cost = 250m,
                ProductType = "frame"
            },
            Model = "RB3025",
            Color = "Dourado",
            Material = "Metal",
            Gender = "Unissex",
            Shape = "Aviador",
            Bridge = 14,
            Temple = 135,
            EyeSize = 58,
            ManufacturerCode = "MFG-RB-3025",
            InternalCode = "INT-RB-AVI"
        };

        var result = await controller.CreateFrame(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        // Assert database persistence
        var savedProduct = await db.Products.FirstOrDefaultAsync(p => p.Sku == "FRAME-SKU-001");
        savedProduct.Should().NotBeNull();
        savedProduct!.ProductType.Should().Be("frame");

        var savedFrame = await db.Frames.FirstOrDefaultAsync(f => f.ProductId == savedProduct.Id);
        savedFrame.Should().NotBeNull();
        savedFrame!.Model.Should().Be("RB3025");

        // Assert audit log creation
        var auditLog = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == "frame.created");
        auditLog.Should().NotBeNull();
        auditLog!.EntityId.Should().Be(savedProduct.Id);
    }

    // 2. CreateLens_CalculatesRefractiveIndexAndProperties_WhenValid
    [Fact]
    public async Task CreateLens_CalculatesRefractiveIndexAndProperties_WhenValid()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new CatalogController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreateLensDto
        {
            Product = new ProductPartDto
            {
                BranchId = branchId,
                Sku = "LENS-SKU-001",
                Name = "Lente Hoya Crizal Sapphire",
                Description = "Lente antirreflexo premium",
                Price = 800m,
                Cost = 300m,
                ProductType = "lens"
            },
            Manufacturer = "Hoya",
            Line = "Miolight 1.67",
            LensType = "monofocal",
            Index = 1.67m,
            Material = "Resina",
            BlueLight = true,
            Photosensitive = false,
            Polarized = false,
            AntiReflective = true,
            WarrantyMonths = 12
        };

        var result = await controller.CreateLens(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        var savedProduct = await db.Products.FirstOrDefaultAsync(p => p.Sku == "LENS-SKU-001");
        savedProduct.Should().NotBeNull();

        var savedLens = await db.Lenses.FirstOrDefaultAsync(l => l.ProductId == savedProduct!.Id);
        savedLens.Should().NotBeNull();
        savedLens!.BlueLight.Should().BeTrue();
        savedLens.AntiReflective.Should().BeTrue();
        savedLens.Index.Should().Be(1.67m);

        var auditLog = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == "lens.created");
        auditLog.Should().NotBeNull();
    }

    // 3. CreatePrescription_Fails_WhenSphericalValueIsOutOfBound
    [Fact]
    public async Task CreatePrescription_Fails_WhenSphericalValueIsOutOfBound()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new PrescriptionsController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreatePrescriptionDto
        {
            BranchId = branchId,
            CustomerId = customerId,
            DoctorId = doctorId,
            ExamDate = DateTime.UtcNow,
            OdSpherical = 31.00m, // Fora do limite (+30.00)
            OeSpherical = 0m
        };

        var result = await controller.CreatePrescription(dto, CancellationToken.None);
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // 4. CreatePrescription_Fails_WhenAxisValueIsOutOfBound
    [Fact]
    public async Task CreatePrescription_Fails_WhenAxisValueIsOutOfBound()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new PrescriptionsController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreatePrescriptionDto
        {
            BranchId = branchId,
            CustomerId = customerId,
            DoctorId = doctorId,
            ExamDate = DateTime.UtcNow,
            OdAxis = 190, // Eixo inválido (deve ser de 0 a 180)
            OeSpherical = 0m
        };

        var result = await controller.CreatePrescription(dto, CancellationToken.None);
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // 5. CreatePrescription_Fails_WhenDnpOrHeightAreOutOfBound
    [Fact]
    public async Task CreatePrescription_Fails_WhenDnpOrHeightAreOutOfBound()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new PrescriptionsController(db, audit);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreatePrescriptionDto
        {
            BranchId = branchId,
            CustomerId = customerId,
            DoctorId = doctorId,
            ExamDate = DateTime.UtcNow,
            DnpOd = 15m, // Menor que 20mm
            OeSpherical = 0m
        };

        var result = await controller.CreatePrescription(dto, CancellationToken.None);
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // 6. CreateOpticalWorkOrder_SavesItemsAndStatusHistory_InDraftState
    [Fact]
    public async Task CreateOpticalWorkOrder_SavesItemsAndStatusHistory_InDraftState()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var prescriptionId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantId.ToString();

        var dto = new CreateWorkOrderDto
        {
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = prescriptionId,
            Notes = "Montar com urgência",
            Items = new List<CreateWorkOrderItemDto>
            {
                new() { Description = "Armação RayBan Aviador", Quantity = 1, UnitPrice = 500m, ItemType = "frame" },
                new() { Description = "Lente Antirreflexo Hoya", Quantity = 2, UnitPrice = 400m, ItemType = "lens" }
            }
        };

        var result = await controller.CreateWorkOrder(dto, CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        // Check if OS and items exist
        var savedWo = await db.OpticalWorkOrders.Include(w => w.Items).FirstOrDefaultAsync();
        savedWo.Should().NotBeNull();
        savedWo!.Status.Should().Be("draft");
        savedWo.Items.Count.Should().Be(2);

        // Check if status history contains the draft log
        var history = await db.OpticalWorkOrderStatusHistories.FirstOrDefaultAsync(h => h.OpticalWorkOrderId == savedWo.Id);
        history.Should().NotBeNull();
        history!.PreviousStatus.Should().BeNull();
        history.NewStatus.Should().Be("draft");

        // Check audit log
        var auditLog = await db.AuditEvents.FirstOrDefaultAsync(a => a.Action == "work_order.created");
        auditLog.Should().NotBeNull();
    }

    // 7. WorkOrder_RequiresTenantIsolation
    [Fact]
    public async Task WorkOrder_RequiresTenantIsolation()
    {
        using var db = CreateContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var audit = new AuditLogService(db);
        var controller = new WorkOrdersController(db, audit, null!);

        // Create OS in Tenant A
        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            PrescriptionId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Status = "draft"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        // Try getting OS as Tenant B
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantB) }
        };
        controller.Request.Headers["X-Tenant-Id"] = tenantB.ToString();

        var result = await controller.GetWorkOrder(wo.Id, CancellationToken.None);
        result.Should().BeOfType<NotFoundResult>();
    }
}




