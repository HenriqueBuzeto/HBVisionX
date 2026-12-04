using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.DTOs.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReceiptApiIntegrationTests
{
    private readonly PostgresTestBase _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public PurchaseReceiptApiIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("SkipMigrations", "true");
                builder.UseSetting("ConnectionStrings:DefaultConnection", _fixture.ConnectionString);
                builder.ConfigureTestServices(services =>
                {
                    // Replace AppDbContext database with our PostgreSQL instance
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseNpgsql(_fixture.ConnectionString);
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
                    });

                    // Add Mock authentication
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "TestScheme";
                        options.DefaultChallengeScheme = "TestScheme";
                        options.DefaultForbidScheme = "TestScheme";
                    })
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", options => { });

                    // Remove background workers to avoid concurrency/database issues during tests
                    var hostedServiceDescriptors = services
                        .Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService))
                        .ToList();
                    foreach (var hostedDescriptor in hostedServiceDescriptors)
                    {
                        services.Remove(hostedDescriptor);
                    }
                });
            });
    }

    [Fact]
    public async Task GetReceipts_EnforcesTenantIsolation()
    {
        // Arrange
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();
        var branchId1 = Guid.NewGuid();
        var branchId2 = Guid.NewGuid();

        using (var context = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId1, branchId1);
            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId2, branchId2);

            context.PurchaseReceipts.Add(new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId1,
                BranchId = branchId1,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000051",
                Status = PurchaseReceiptStatus.Draft,
                SourceType = "MANUAL_AUTHORIZED"
            });

            context.PurchaseReceipts.Add(new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId2,
                BranchId = branchId2,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000052",
                Status = PurchaseReceiptStatus.Draft,
                SourceType = "MANUAL_AUTHORIZED"
            });

            await context.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId1.ToString());

        // Act
        var response = await client.GetAsync("/api/purchase-receipts");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("000051");
        content.Should().NotContain("000052"); // Tenant 2's receipt is isolated
    }

    [Fact]
    public async Task GetReceipts_Unauthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var client = _factory.CreateClient(); // No auth header

        // Act
        var response = await client.GetAsync("/api/purchase-receipts");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PostReceipt_MissingPostPermission_ReturnsForbidden()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Permissions", "purchases.receipt.view"); // view only, missing post

        // Act
        var response = await client.PostAsync($"/api/purchase-receipts/{Guid.NewGuid()}/post", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ReverseReceipt_MissingReversePermission_ReturnsForbidden()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Permissions", "purchases.receipt.view"); // view only, missing reverse

        // Act
        var response = await client.PostAsJsonAsync($"/api/purchase-receipts/{Guid.NewGuid()}/reverse", "Motivo de estorno");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ScanReceipt_VersionConflict_ReturnsConflict409()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var receiptId = Guid.NewGuid();

        using (var context = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.PurchaseReceipts.Add(new PurchaseReceipt
            {
                Id = receiptId,
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000073",
                Status = PurchaseReceiptStatus.Draft,
                SourceType = "MANUAL_AUTHORIZED",
                Version = 5 // Current version in db is 5
            });

            await context.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());

        var scanDto = new ScanRequestDto
        {
            Barcode = "CODE-123",
            Quantity = 1,
            Version = 4 // Sending obsolete version 4
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/purchase-receipts/{receiptId}/scan", scanDto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Conflito de versão");
    }

    [Fact]
    public async Task CreateReceipt_InvalidData_ReturnsBadRequestProblemDetails()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        var tenant = Guid.NewGuid();
        using (var db = _fixture.CreateContext()) await PostgresTestBase.SeedRequiredRelationsAsync(db,tenant,Guid.NewGuid());
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Permissions", "purchases.receipt.create");

        // Act - Sending invalid body (null DTO)
        var response = await client.PostAsJsonAsync<CreatePurchaseReceiptDto?>("/api/purchase-receipts", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("type").And.Contain("title").And.Contain("status"); // Standard ProblemDetails fields
    }
}

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("Authorization"))
        {
            return Task.FromResult(AuthenticateResult.Fail("Missing Authorization Header"));
        }

        var tenantId = Guid.NewGuid().ToString();
        if (Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeaderValue))
        {
            tenantId = tenantHeaderValue.ToString();
        }

        var permissions = new List<string>
        {
            "purchases.receipt.view",
            "purchases.receipt.view_cost",
            "purchases.receipt.post",
            "purchases.receipt.reverse",
            "purchases.receipt.create",
            "purchases.receipt.manual.create"
        };

        if (Request.Headers.TryGetValue("X-Permissions", out var permissionsHeaderValue))
        {
            permissions = permissionsHeaderValue.ToString().Split(',').Select(p => p.Trim()).ToList();
        }
        else if (Request.Headers.TryGetValue("X-Test-Permissions", out var testPermissionsHeaderValue))
        {
            permissions = testPermissionsHeaderValue.ToString().Split(',').Select(p => p.Trim()).ToList();
        }

        var userId = Guid.NewGuid().ToString();
        if (Request.Headers.TryGetValue("X-User-Id", out var userHeaderValue))
        {
            userId = userHeaderValue.ToString();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim("tenant_id", tenantId)
        };

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var identity = new ClaimsIdentity(claims, "TestScheme");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "TestScheme");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
