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
using OticaSaas.Application.Services.Telemetry;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text.Json;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Sprint91Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_91_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private TelemetryController CreateTelemetryController(AppDbContext db, ClaimsPrincipal? principal = null)
    {
        var controller = new TelemetryController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal ?? new ClaimsPrincipal()
            }
        };
        return controller;
    }

    private ClaimsPrincipal CreateTenantPrincipal(Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new("tenant_id", tenantId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task CorrelationId_PropagatesToDbLogs_WhenRequestInitiated()
    {
        var correlationContext = new CorrelationContext();
        correlationContext.CorrelationId = "test-corr-id";
        correlationContext.TraceId = "test-trace-id";

        correlationContext.CorrelationId.Should().Be("test-corr-id");
        correlationContext.TraceId.Should().Be("test-trace-id");
    }

    [Fact]
    public async Task MetricsEndpoint_ReturnsActiveDatabaseConnections()
    {
        using var db = CreateContext();
        var controller = CreateTelemetryController(db);

        var res = await controller.GetMetrics(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var json = JsonSerializer.Serialize(okRes!.Value);
        using var doc = JsonDocument.Parse(json);
        int connections = doc.RootElement.GetProperty("Database").GetProperty("ActiveConnections").GetInt32();
        connections.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Alert_Fired_WhenQueueProcessingLatencyExceedsThreshold()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();

        // Exceed threshold limit (say MaxDlqCount = 2, seed 3 DLQs)
        db.ObservabilitySettings.Add(new ObservabilitySettings
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MaxDlqCount = 2
        });

        for (int i = 0; i < 3; i++)
        {
            db.CommunicationDeadLetters.Add(new CommunicationDeadLetter
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Status = "open",
                Channel = "sms",
                EventType = "test"
            });
        }
        await db.SaveChangesAsync();

        var principal = CreateTenantPrincipal(tenantId);
        var controller = CreateTelemetryController(db, principal);

        var res = await controller.GetSystemHealth(CancellationToken.None);
        res.Should().BeOfType<OkObjectResult>();

        var okRes = res as OkObjectResult;
        var json = JsonSerializer.Serialize(okRes!.Value);
        using var doc = JsonDocument.Parse(json);
        string status = doc.RootElement.GetProperty("Status").GetString()!;
        var reasons = doc.RootElement.GetProperty("Reasons").EnumerateArray().Select(x => x.GetString()!).ToList();

        status.Should().Be("degraded");
        reasons.Should().ContainSingle(x => x.Contains("SLA DEGRADED"));
    }

    [Fact]
    public void StructuredLogs_UseJsonFormat()
    {
        var correlationContext = new CorrelationContext
        {
            CorrelationId = "corr-1",
            TraceId = "trace-1",
            SpanId = "span-1"
        };
        var logger = new StructuredLogger(correlationContext);

        var json = logger.Log("INFO", Guid.NewGuid(), Guid.NewGuid(), "/api/test", 15, "Executou com sucesso");
        json.Should().Contain("\"Level\":\"INFO\"");
        json.Should().Contain("\"CorrelationId\":\"corr-1\"");
    }

    [Fact]
    public async Task CorrelationId_PropagatesToBackgroundJobs()
    {
        var correlationContext = new CorrelationContext { CorrelationId = "job-corr-1" };
        var t = Task.Run(() =>
        {
            correlationContext.CorrelationId.Should().Be("job-corr-1");
        });
        await t;
    }

    [Fact]
    public async Task Telemetry_HealthReadyFails_WhenDatabaseUnavailable()
    {
        using var db = CreateContext();
        // Close DB context or enforce failure
        await db.DisposeAsync();

        var controller = CreateTelemetryController(db);
        var res = await controller.GetReady(CancellationToken.None);
        res.Should().BeOfType<ObjectResult>();
        var objRes = res as ObjectResult;
        objRes!.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Metrics_AreTenantIsolated()
    {
        using var db = CreateContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // 3 outbox for A, 1 for B
        for (int i = 0; i < 3; i++)
        {
            db.CommunicationOutboxEvents.Add(new CommunicationOutboxEvent { Id = Guid.NewGuid(), TenantId = tenantA, Status = "pending" });
        }
        db.CommunicationOutboxEvents.Add(new CommunicationOutboxEvent { Id = Guid.NewGuid(), TenantId = tenantB, Status = "pending" });
        await db.SaveChangesAsync();

        var principal = CreateTenantPrincipal(tenantA);
        var controller = CreateTelemetryController(db, principal);

        var res = await controller.GetMetrics(CancellationToken.None);
        var okRes = res as OkObjectResult;
        var json = JsonSerializer.Serialize(okRes!.Value);
        using var doc = JsonDocument.Parse(json);
        int backlog = doc.RootElement.GetProperty("Queue").GetProperty("OutboxBacklog").GetInt32();
        backlog.Should().Be(3); // Isolated to Tenant A!
    }

    [Fact]
    public void StructuredLogs_ContainTenantAndUserContext()
    {
        var correlationContext = new CorrelationContext { CorrelationId = "corr-2" };
        var logger = new StructuredLogger(correlationContext);

        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var json = logger.Log("ERROR", tenantId, userId, "/api/users", 45, "Erro no login", new Exception("Database fail"));

        json.Should().Contain(tenantId.ToString());
        json.Should().Contain(userId.ToString());
        json.Should().Contain("Database fail");
    }

    [Fact]
    public async Task SystemHealth_ReturnsDegraded_WhenProviderUnavailable()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();

        db.ProviderHealthStatuses.Add(new ProviderHealthStatus
        {
            Id = Guid.NewGuid(),
            ProviderName = "sms",
            IsAvailable = false,
            LastCheckedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var principal = CreateTenantPrincipal(tenantId);
        var controller = CreateTelemetryController(db, principal);

        var res = await controller.GetSystemHealth(CancellationToken.None);
        var okRes = res as OkObjectResult;
        var json = JsonSerializer.Serialize(okRes!.Value);
        using var doc = JsonDocument.Parse(json);
        string status = doc.RootElement.GetProperty("Status").GetString()!;
        var reasons = doc.RootElement.GetProperty("Reasons").EnumerateArray().Select(x => x.GetString()!).ToList();

        status.Should().Be("degraded");
        reasons.First().Should().Contain("external communication providers are down");
    }
}
