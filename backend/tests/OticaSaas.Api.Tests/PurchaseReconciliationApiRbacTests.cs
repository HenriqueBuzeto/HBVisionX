using System;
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
public class PurchaseReconciliationApiRbacTests
{
    private readonly PostgresTestBase _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public PurchaseReconciliationApiRbacTests(PostgresTestBase fixture)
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

    [Fact]
    public async Task OverrideDivergence_WithoutPermission_ShouldReturn403()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        // Client WITHOUT purchases.reconciliation.override_divergence
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var recId = Guid.NewGuid();
        var divId = Guid.NewGuid();

        client.DefaultRequestHeaders.Add("X-Branch-Id", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Idempotency-Key", Guid.NewGuid().ToString());
        
        var request = new OverrideReconciliationDivergenceRequest(1, "ERROR", "Reason", true);
        var response = await client.PostAsJsonAsync($"/api/purchase-reconciliations/{recId}/divergences/{divId}/override", request);
        
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
