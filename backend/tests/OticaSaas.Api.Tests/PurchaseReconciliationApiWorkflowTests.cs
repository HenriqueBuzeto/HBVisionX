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
using OticaSaas.Api.Contracts;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class PurchaseReconciliationApiWorkflowTests
{
    private readonly PostgresTestBase _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public PurchaseReconciliationApiWorkflowTests(PostgresTestBase fixture)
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

    private HttpClient CreateClientWithClaims(Guid tenantId, Guid userId, params string[] permissions)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.ToString());
        client.DefaultRequestHeaders.Add("X-User-Id", userId.ToString());
        
        if (permissions != null && permissions.Any())
        {
            client.DefaultRequestHeaders.Add("X-Test-Permissions", string.Join(",", permissions));
        }

        return client;
    }

    [Fact]
    public async Task ResolveDivergence_NoIdempotencyKey_ShouldReturn422()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClientWithClaims(tenantId, userId, "purchases.reconciliation.resolve_divergence");

        var recId = Guid.NewGuid();
        var divId = Guid.NewGuid();

        var branch=Guid.NewGuid();
        using (var db = _fixture.CreateContext()) await PostgresTestBase.SeedRequiredRelationsAsync(db,tenantId,branch);
        client.DefaultRequestHeaders.Add("X-Branch-Id", branch.ToString());
        
        var request = new ResolveReconciliationDivergenceRequest(1, "TEST", "Reason");
        var response = await client.PostAsJsonAsync($"/api/purchase-reconciliations/{recId}/divergences/{divId}/resolve", request);
        
        // This will be caught by the generic HandleException and wrapped as 422
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}
