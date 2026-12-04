using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Api.Contracts;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReconciliationApiConcurrencyTests
{
    private readonly PostgresTestBase _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public PurchaseReconciliationApiConcurrencyTests(PostgresTestBase fixture)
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
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseNpgsql(_fixture.ConnectionString);
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
                    });

                    services.AddAuthentication("TestScheme")
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", options => { });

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

    private HttpClient CreateClient(Guid tenantId, Guid userId, params string[] permissions)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());
        client.DefaultRequestHeaders.Add("X-User-Id", userId.ToString());
        
        if (permissions != null && permissions.Any())
            client.DefaultRequestHeaders.Add("X-Test-Permissions", string.Join(",", permissions));

        return client;
    }

    private async Task<(Guid ReconciliationId, Guid DivergenceId, Guid BranchId)> SeedDataAsync(Guid tenantId)
    {
        using var db = _fixture.CreateContext();
        var branchId = Guid.NewGuid();
        var recId = Guid.NewGuid();
        var divId = Guid.NewGuid();

        var supplierId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, supplierId);

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, AccessKey = "12345678901234567890123456789012345678901234", Status = "PROCESSED", SupplierId = supplierId
        };
        db.SupplierInvoices.Add(invoice);

        var rec = new PurchaseReconciliation
        {
            Id = recId, TenantId = tenantId, BranchId = branchId, SupplierInvoiceId = invoice.Id, SupplierId = supplierId, Status = "DIVERGENT", Number = "TEST", Version = 5, ReconciliationCycle = 1
        };
        db.PurchaseReconciliations.Add(rec);

        db.PurchaseReconciliationDivergences.Add(new PurchaseReconciliationDivergence
        {
            Id = divId, TenantId = tenantId, PurchaseReconciliationId = recId, Code = "DIV1", Category = "QUANTITY", Severity = "WARNING", Status = "OPEN", IsActive = true, SourceVersion = 5
        });

        await db.SaveChangesAsync();
        return (recId, divId, branchId);
    }

    [Fact]
    public async Task ResolveDivergence_WithOutdatedVersion_ShouldReturn409()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.resolve_divergence");

        var (recId, divId, branchId) = await SeedDataAsync(tenantId);

        client.DefaultRequestHeaders.Add("X-Branch-Id", branchId.ToString());
        client.DefaultRequestHeaders.Add("X-Idempotency-Key", Guid.NewGuid().ToString());
        
        // Use an outdated version (4 instead of 5)
        var request = new ResolveReconciliationDivergenceRequest(4, "PHYSICAL_COUNT", "Counted again");
        var response = await client.PostAsJsonAsync($"/api/purchase-reconciliations/{recId}/divergences/{divId}/resolve", request);
        
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("PURCHASE_RECONCILIATION_VERSION_CONFLICT");
    }
}
