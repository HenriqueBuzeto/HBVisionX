using OticaSaas.Api.Security;
using Microsoft.AspNetCore.Authorization;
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
using OticaSaas.Application.Services.CustomerExperience;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint41ATests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_41a_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private CustomerTrackingController CreateTrackingController(AppDbContext db, PublicTrackingRateLimiter rateLimiter)
    {
        var timelineService = new CustomerTimelineService();
        var audit = new AuditLogService(db);
        var controller = new CustomerTrackingController(db, timelineService, audit, rateLimiter);
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        return controller;
    }

    private CustomerDocumentController CreateDocumentController(AppDbContext db, PublicTrackingRateLimiter rateLimiter)
    {
        var audit = new AuditLogService(db);
        var controller = new CustomerDocumentController(db, audit, rateLimiter);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    [Fact]
    public async Task Tracking_RetrievesPublicWorkOrder_WithValidTrackingCode()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Filial Centro" };
        db.Branches.Add(branch);

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos" };
        db.Customers.Add(customer);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-TESTCODE"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        var res = await controller.GetByTrackingCode("OR-2026-TESTCODE", CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var dto = okRes!.Value as PublicWorkOrderDto;
        dto.Should().NotBeNull();
        dto!.TrackingCode.Should().Be("OR-2026-TESTCODE");
        dto.Status.Should().Be("Seu óculos está pronto para retirada na loja! 🎉");
        dto.BranchName.Should().Be("Filial Centro");
    }

    [Fact]
    public async Task Tracking_FailsWith404Generic_WithInvalidTrackingCode()
    {
        using var db = CreateContext();
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        var res = await controller.GetByTrackingCode("OR-2026-NOTFOUND", CancellationToken.None);
        res.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Tracking_TimelineIsTranslatedToFriendlyLanguage()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos" };
        db.Customers.Add(customer);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "quality_check",
            TrackingCode = "OR-2026-TIMELINE"
        };
        db.OpticalWorkOrders.Add(wo);

        var timeline1 = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OpticalWorkOrderId = wo.Id,
            EventType = "status_changed",
            NewStatus = "draft",
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-30)
        };
        var timeline2 = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OpticalWorkOrderId = wo.Id,
            EventType = "status_changed",
            NewStatus = "quality_check",
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.OpticalWorkOrderTimelines.Add(timeline1);
        db.OpticalWorkOrderTimelines.Add(timeline2);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        var res = await controller.GetByTrackingCode("OR-2026-TIMELINE", CancellationToken.None);
        var okRes = res as OkObjectResult;
        var dto = okRes!.Value as PublicWorkOrderDto;

        dto!.Timeline.Should().HaveCount(2);
        dto.Timeline[0].Message.Should().Be("Pedido registrado na loja.");
        dto.Timeline[1].Message.Should().Be("Seu óculos foi montado e está em controle de qualidade.");
    }

    [Fact]
    public async Task Tracking_NeverExposesInternalSensitiveData()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos" };
        db.Customers.Add(customer);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-SENSITIVE"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        var res = await controller.GetByTrackingCode("OR-2026-SENSITIVE", CancellationToken.None);
        var okRes = res as OkObjectResult;
        
        // Assert serialization shape (or verify fields via reflection/dto properties)
        var dto = okRes!.Value as PublicWorkOrderDto;
        dto.Should().NotBeNull();
        
        // Ensure no internal DB fields exist in DTO
        var type = typeof(PublicWorkOrderDto);
        type.GetProperties().Any(p => p.Name == "TenantId" || p.Name == "BranchId" || p.Name == "CustomerId" || p.Name == "SaleId" || p.Name == "PrescriptionId").Should().BeFalse();
    }

    [Fact]
    public void Tracking_RequiresNoAuthentication()
    {
        var type = typeof(CustomerTrackingController);
        var attributes = type.GetCustomAttributes(typeof(AllowAnonymousAttribute), true);
        attributes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Documents_AuditLogsDownloadedDocuments()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-AUDIT"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateDocumentController(db, rateLimiter);

        var res = await controller.DownloadDocument("OR-2026-AUDIT", "warranty", CancellationToken.None);
        res.Should().BeOfType<FileContentResult>();

        // Verify audit log
        var audit = await db.AuditEvents.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Action == "document.downloaded");
        audit.Should().NotBeNull();
    }

    [Fact]
    public async Task Documents_BlocksPrivateDownloads_WithoutLogin()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-BLOCK"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateDocumentController(db, rateLimiter);

        // Try downloading unauthorized recipe/prescription type
        var res = await controller.DownloadDocument("OR-2026-BLOCK", "prescription_full", CancellationToken.None);
        res.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Tracking_AllowsMascaradCustomerName()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos Da Silva" };
        db.Customers.Add(customer);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-MASK"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        var res = await controller.GetByTrackingCode("OR-2026-MASK", CancellationToken.None);
        var okRes = res as OkObjectResult;
        var dto = okRes!.Value as PublicWorkOrderDto;

        dto!.CustomerName.Should().Be("Henrique B.");
    }

    [Fact]
    public async Task Tracking_EnforcesRateLimitOnPublicEndpoint()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Filial Centro" };
        db.Branches.Add(branch);

        var customer = new Customer { Id = customerId, TenantId = tenantId, Name = "Henrique Bastos" };
        db.Customers.Add(customer);

        var wo = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            PrescriptionId = Guid.NewGuid(),
            Status = "ready_for_delivery",
            TrackingCode = "OR-2026-LIMIT"
        };
        db.OpticalWorkOrders.Add(wo);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var rateLimiter = new PublicTrackingRateLimiter(cache);
        var controller = CreateTrackingController(db, rateLimiter);

        // Consume rate limit up to 10
        for (int i = 0; i < 10; i++)
        {
            var res = await controller.GetByTrackingCode("OR-2026-LIMIT", CancellationToken.None);
            res.Should().BeOfType<OkObjectResult>();
        }

        // 11th request should return 429 TooManyRequests
        var resLimit = await controller.GetByTrackingCode("OR-2026-LIMIT", CancellationToken.None);
        resLimit.Should().BeOfType<ObjectResult>();
        var objRes = resLimit as ObjectResult;
        objRes!.StatusCode.Should().Be(429);
    }
}

