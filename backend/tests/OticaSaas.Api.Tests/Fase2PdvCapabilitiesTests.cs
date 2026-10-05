using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class Fase2PdvCapabilitiesTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_fase2_pdv_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId, string role, Guid tenantId)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task TenantFeatureService_IsFiscalEnabledAsync_ReturnsCorrectValue()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();

        // 1. Setup tenant features with FiscalEnabled = true
        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FiscalEnabled = true
        };
        db.TenantFeatures.Add(features);
        await db.SaveChangesAsync();

        var service = new TenantFeatureService(db);

        // Act
        var result = await service.IsFiscalEnabledAsync(tenantId, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task AuthController_MyCapabilities_ReturnsNfceEmissionAvailableFalse_ForPhase2()
    {
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Setup tenant features with FiscalEnabled = true
        var features = new TenantFeatures
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FiscalEnabled = true
        };
        db.TenantFeatures.Add(features);
        await db.SaveChangesAsync();

        // Setup service provider
        var services = new ServiceCollection();
        services.AddScoped<TenantFeatureService>(_ => new TenantFeatureService(db));
        var serviceProvider = services.BuildServiceProvider();

        // Setup controller
        var controller = new AuthController(
            db,
            null!, // not used in capabilities
            serviceProvider,
            NullLogger<AuthController>.Instance
        );
        var httpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId, "Vendedor", tenantId) };
        httpContext.Request.Headers["X-Tenant-Id"] = tenantId.ToString();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        // Act
        var result = await controller.MyCapabilities(CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var json = System.Text.Json.JsonSerializer.Serialize(okResult.Value);
        var value = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(json);
        
        bool fiscalEnabled = value.GetProperty("data").GetProperty("fiscalEnabled").GetBoolean();
        bool nfceEmissionAvailable = value.GetProperty("data").GetProperty("nfceEmissionAvailable").GetBoolean();

        fiscalEnabled.Should().BeTrue();
        nfceEmissionAvailable.Should().BeFalse("NFC-e emission must be false in Phase 2");
    }
}
