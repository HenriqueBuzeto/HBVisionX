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
using OticaSaas.Api.Security;
using OticaSaas.Application.Features.Stock.Commands.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class InventoryRbacIntegrationTests : PostgresTestBase
{
    private readonly WebApplicationFactory<Program> _factory;

    public InventoryRbacIntegrationTests()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("SkipMigrations", "true");
                builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
                builder.UseSetting("Security:EnforcementMode", "Enforced");
                builder.ConfigureTestServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseNpgsql(ConnectionString);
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
    public async Task Inventory_Counter_CannotApproveOrPost()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var inventoryId = Guid.NewGuid();

        // Client WITH stock.inventory.count, WITHOUT stock.inventory.approve or stock.inventory.post
        var client = CreateClient(tenantId, userId, Permissions.Stock.InventoryCount);

        var request = new SubmitInventoryCountCommand { ProductId = Guid.NewGuid(), CountedQuantity = 5 };
        
        // This will fail validation because inventory doesn't exist, but it should return 500/400, NOT 403.
        // Actually, let's just assert 403 on the ones we shouldn't have access to.
        
        var approveResponse = await client.PostAsync($"/api/stock-inventories/{inventoryId}/approve", null);
        if (approveResponse.StatusCode != HttpStatusCode.Forbidden)
        {
            var content = await approveResponse.Content.ReadAsStringAsync();
            throw new Exception($"Expected 403 Forbidden but got {approveResponse.StatusCode} with body: {content}");
        }
        approveResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        
        var postResponse = await client.PostAsync($"/api/stock-inventories/{inventoryId}/post", null);
        postResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var startResponse = await client.PostAsync($"/api/stock-inventories/{inventoryId}/start", null);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
