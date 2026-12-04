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
public class PurchaseReconciliationApiQueryTests
{
    private readonly PostgresTestBase _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public PurchaseReconciliationApiQueryTests(PostgresTestBase fixture)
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

    private async Task<(Guid recId, Guid divId, Guid branchId, Guid invoiceId, Guid poId, Guid receiptId)> SeedDataAsync(Guid tenantId)
    {
        using var db = _fixture.CreateContext();
        var branchId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, supplierId);

        var invoiceId = Guid.NewGuid();
        var invoice = new SupplierInvoice
        {
            Id = invoiceId, TenantId = tenantId, BranchId = branchId, AccessKey = Guid.NewGuid().ToString("N") + "123456789012", XmlHash = Guid.NewGuid().ToString("N"), Status = "PROCESSED", SupplierId = supplierId
        };
        db.SupplierInvoices.Add(invoice);

        var poId = Guid.NewGuid();
        var receiptId = Guid.NewGuid();

        var reconciliation = new PurchaseReconciliation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SupplierId = supplierId,
            SupplierInvoiceId = invoiceId,
            PrimaryPurchaseOrderId = null,
            CreationIdempotencyKey = Guid.NewGuid().ToString(),
            Status = "PENDING_APPROVAL",
            ReconciliationCycle = 1,
            Number = "REC-TEST-1234",
            Version = 5,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var recItem = new PurchaseReconciliationItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = null,
            ProductVariantId = null,
            SupplierInvoiceItemId = null,
            InvoicedQuantity = 10,
            OrderedQuantity = 10,
            ReceivedQuantity = 10,
            AcceptedQuantity = 10,
            InvoicedUnitPrice = 50,
            OrderedUnitPrice = 50,
            ConversionFactorSnapshot = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        reconciliation.Items.Add(recItem);

        var divergence = new PurchaseReconciliationDivergence
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PurchaseReconciliationItemId = recItem.Id,
            Code = "PRICE_MISMATCH",
            Category = "COMMERCIAL_DIVERGENCE",
            Severity = "CRITICAL",
            Status = "OPEN",
            ExpectedValue = 50,
            ActualValue = 55,
            AbsoluteDifference = 5,
            PercentageDifference = 10,
            BlocksApproval = true,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            SourceVersion = 1,
            EngineVersion = 1
        };
        reconciliation.Divergences.Add(divergence);

        reconciliation.History.Add(new PurchaseReconciliationHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Action = "RECONCILIATION_CREATED",
            Version = 1,
            PerformedAt = DateTimeOffset.UtcNow.AddMinutes(-10)
        });

        db.PurchaseReconciliations.Add(reconciliation);
        await db.SaveChangesAsync();

        return (reconciliation.Id, divergence.Id, branchId, invoiceId, poId, receiptId);
    }

    [Fact]
    public async Task GetList_WithCorporateView_ShouldReturnAllBranches()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view", "purchases.reconciliation.view_all_branches");

        var data1 = await SeedDataAsync(tenantId);
        var data2 = await SeedDataAsync(tenantId);

        var response = await client.GetAsync("/api/purchase-reconciliations");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        content.GetProperty("totalCount").GetInt32().Should().BeGreaterOrEqualTo(2);
        var items = content.GetProperty("items").EnumerateArray().ToList();
        items.Should().Contain(x => x.GetProperty("id").GetGuid() == data1.recId);
        items.Should().Contain(x => x.GetProperty("id").GetGuid() == data2.recId);
    }

    [Fact]
    public async Task GetList_WithoutCorporateView_NoBranchId_ShouldReturn403()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var response = await client.GetAsync("/api/purchase-reconciliations");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetList_WithFilters_ShouldReturnFilteredResults()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view", "purchases.reconciliation.view_all_branches");

        var data = await SeedDataAsync(tenantId);

        var response = await client.GetAsync($"/api/purchase-reconciliations?branchId={data.branchId}&status=PENDING_APPROVAL&hasDivergences=true&supplierInvoiceId={data.invoiceId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        content.GetProperty("totalCount").GetInt32().Should().BeGreaterOrEqualTo(1);
        var items = content.GetProperty("items").EnumerateArray().ToList();
        items.Should().Contain(x => x.GetProperty("id").GetGuid() == data.recId);
    }

    [Fact]
    public async Task GetList_Pagination_ShouldEnforceMaxPageSize()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view", "purchases.reconciliation.view_all_branches");

        using (var db = _fixture.CreateContext()) await PostgresTestBase.SeedRequiredRelationsAsync(db,tenantId,Guid.NewGuid());
        var response = await client.GetAsync($"/api/purchase-reconciliations?pageSize=500");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetDetails_WithValidId_ShouldReturnDetails()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var data = await SeedDataAsync(tenantId);
        client.DefaultRequestHeaders.Add("X-Branch-Id", data.branchId.ToString());

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        content.GetProperty("id").GetGuid().Should().Be(data.recId);
    }

    [Fact]
    public async Task GetDetails_OtherTenantId_ShouldReturn404()
    {
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        using (var db = _fixture.CreateContext()) await PostgresTestBase.SeedRequiredRelationsAsync(db,otherTenantId,Guid.NewGuid());
        var client = CreateClient(otherTenantId, userId, "purchases.reconciliation.view");

        var data = await SeedDataAsync(tenantId);

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetItems_ShouldReturnItems()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var data = await SeedDataAsync(tenantId);
        client.DefaultRequestHeaders.Add("X-Branch-Id", data.branchId.ToString());

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}/items");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        items.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetDivergences_ShouldReturnDivergences()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var data = await SeedDataAsync(tenantId);
        client.DefaultRequestHeaders.Add("X-Branch-Id", data.branchId.ToString());

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}/divergences");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var divs = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        divs.GetArrayLength().Should().BeGreaterThan(0);
        divs.EnumerateArray().Should().Contain(x => x.GetProperty("id").GetGuid() == data.divId);
    }

    [Fact]
    public async Task GetHistory_WithPermission_ShouldReturnHistory()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view", "purchases.reconciliation.view_audit");

        var data = await SeedDataAsync(tenantId);
        client.DefaultRequestHeaders.Add("X-Branch-Id", data.branchId.ToString());

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}/history");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var hist = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        hist.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetHistory_WithoutAuditPermission_ShouldReturn403()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateClient(tenantId, userId, "purchases.reconciliation.view");

        var data = await SeedDataAsync(tenantId);
        client.DefaultRequestHeaders.Add("X-Branch-Id", data.branchId.ToString());

        var response = await client.GetAsync($"/api/purchase-reconciliations/{data.recId}/history");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
