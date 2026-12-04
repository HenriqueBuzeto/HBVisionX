using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

// Real HTTP pipeline and JWT authentication; no fake authentication or EF InMemory.
public sealed class P0CommercialJourneyTests : PostgresTestBase
{
    private static async Task<JsonElement> ReadSuccessAsync(HttpResponseMessage response, string operation)
    {
        Assert.True(response.IsSuccessStatusCode, $"{operation}: HTTP {(int)response.StatusCode}");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    [Fact]
    public async Task Signup_Login_Refresh_TenantIsolation_Sale_Complete_Cancel()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("SkipMigrations", "true");
            builder.UseSetting("DemoData:Enabled", "false");
            builder.UseSetting("Security:EnforcementMode", "Enforced");
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("Jwt:SigningKey", "p0-integration-test-only-signing-key-never-production-2026");
            builder.UseSetting("Jwt:Issuer", "P0Integration");
            builder.UseSetting("Jwt:Audience", "P0Integration");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(ConnectionString)
                    .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));
                services.RemoveAll<IHostedService>();
            });
        });
        using var client = factory.CreateClient();
        var slug = "p0-" + Guid.NewGuid().ToString("N");
        const string password = "Test-only!P0-2026";
        var signup = await ReadSuccessAsync(await client.PostAsJsonAsync("/auth/signup-v2", new
        {
            tradeName = "P0 Test", legalName = "P0 Test Ltda", cnpj = "11222333000181",
            domainSlug = slug, firstName = "P0", lastName = "Operator",
            secondaryEmail = slug + "@example.invalid", password, planCode = "BASIC", acceptTerms = true
        }), "signup");
        var identity = signup.GetProperty("data").GetProperty("auth").GetProperty("user");
        var tenantId = identity.GetProperty("tenantId").GetGuid();
        var branchId = identity.GetProperty("branchId").GetGuid();
        var userId = identity.GetProperty("id").GetGuid();
        var email = identity.GetProperty("email").GetString();

        // Gate 10: Signup-v2 creates tenants as pending_approval; approve the test tenant before login.
        using (var db = CreateContext())
        {
            var createdTenant = await db.Tenants.FirstAsync(t => t.Id == tenantId);
            createdTenant.Status = "active";
            await db.SaveChangesAsync();
        }

        var login = (await ReadSuccessAsync(await client.PostAsJsonAsync("/auth/login",
            new { email, password, tenantId }), "login")).GetProperty("data");
        var refresh = login.GetProperty("refreshToken").GetString();
        using (var db = CreateContext())
        {
            Assert.False(await db.RefreshTokens.AnyAsync(t => t.TokenHash == refresh));
        }
        var rotated = (await ReadSuccessAsync(await client.PostAsJsonAsync("/auth/refresh",
            new { refreshToken = refresh }), "refresh")).GetProperty("data");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/auth/refresh",
            new { refreshToken = refresh })).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rotated.GetProperty("accessToken").GetString());
        await ReadSuccessAsync(await client.GetAsync("/auth/me"), "identity");

        var otherTenant = Guid.NewGuid();
        var otherBranch = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var secondWarehouseId=Guid.NewGuid();
        using (var db = CreateContext())
        {
            db.Tenants.Add(new Tenant { Id = otherTenant, Name = "Foreign tenant", Status = "active" });
            db.Branches.Add(new Branch { Id = otherBranch, TenantId = otherTenant, Name = "Foreign branch" });
            db.Warehouses.Add(new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "P0 warehouse" });
            db.Warehouses.Add(new Warehouse { Id=secondWarehouseId,TenantId=tenantId,BranchId=branchId,Name="P0 second warehouse" });
            db.Products.Add(new Product { Id = productId, TenantId = tenantId, Name = "P0 product", Sku = slug, ProductType = "accessory", Price = 100m });
            db.StockBalances.Add(new StockBalance { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId,
                WarehouseId = warehouseId, ProductId = productId, PhysicalQuantity = 1, AverageCost = 25, CostStatus = "FINAL" });
            db.StockBalances.Add(new StockBalance { Id=Guid.NewGuid(),TenantId=tenantId,BranchId=branchId,WarehouseId=secondWarehouseId,ProductId=productId,PhysicalQuantity=1,AverageCost=35,CostStatus="FINAL" });
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/sales/draft", new { branchId = otherBranch })).StatusCode);
        var cash = await ReadSuccessAsync(await client.PostAsJsonAsync("/finance/cash-sessions",
            new { branchId, cashId = slug, openedBy = userId, openingAmount = 0 }), "open cash");
        var cashSessionId = cash.GetProperty("id").GetGuid();
        var sale = await ReadSuccessAsync(await client.PostAsJsonAsync("/sales/draft",
            new { branchId, cashSessionId }), "draft");
        var saleId = sale.GetProperty("id").GetGuid();
        var itemPayload=new {items=new[]{new {productId,quantity=2,unitPrice=100,discountPercentage=0}},orderDiscountAmount=20m};
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/items/set",itemPayload),"set items");
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/items/set",itemPayload),"repeat items");
        var paymentPayload=new {payments=new[]{new {cashSessionId,method="cash",amount=200m}}};
        var payment=await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/payments/set",paymentPayload),"set payments");
        Assert.Equal(20m,payment.GetProperty("changeAmount").GetDecimal());
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/payments/set",paymentPayload),"repeat payments");
        var key = Guid.NewGuid().ToString("N");
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/complete",
            new { idempotencyKey = key }), "complete");
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/complete",
            new { idempotencyKey = key }), "repeat complete");
        using (var db = CreateContext())
        {
            Assert.Equal("completed", (await db.Sales.SingleAsync(s => s.Id == saleId)).Status);
            Assert.Equal(180m,(await db.Sales.SingleAsync(s=>s.Id==saleId)).TotalAmount);
            Assert.Equal(180m,await db.CashMovements.Where(m=>m.CorrelationId==saleId).SumAsync(m=>m.Amount));
            Assert.Single(await db.SalePayments.Where(p=>p.SaleId==saleId).ToListAsync());
            Assert.Equal(0m,await db.StockBalances.Where(s=>s.ProductId==productId).SumAsync(s=>s.PhysicalQuantity));
            Assert.Equal(60m,(await db.SaleItems.SingleAsync(i=>i.SaleId==saleId)).TotalCostSnapshot);
            Assert.Equal(2,await db.StockMovements.CountAsync(m=>m.ReferenceId==saleId && m.PhysicalDelta<0));
        }
        // Independent stock fixture: validate the dashboard against every commitment,
        // not just the zero balance produced by the sale.
        using (var db = CreateContext())
        {
            var extraProductId = Guid.NewGuid();
            db.Products.Add(new Product { Id=extraProductId, TenantId=tenantId, Name="Stock KPI fixture", Sku=slug+"-kpi", ProductType="accessory", Price=10m });
            db.StockBalances.Add(new StockBalance { Id=Guid.NewGuid(), TenantId=tenantId, BranchId=branchId,
                WarehouseId=warehouseId, ProductId=extraProductId, PhysicalQuantity=100m, ReservedQuantity=10m,
                BlockedQuantity=5m, QuarantineQuantity=5m, LegacyInTransferQuantity=10m, LegacyInConditionalQuantity=5m,
                AverageCost=2m, CostStatus="FINAL" });
            await db.SaveChangesAsync();
        }
        foreach(var section in new[]{"visao-geral","comercial","filiais","estoque","financeiro","forecast","laboratorio","operacoes","clientes","metas","alertas"})
        {
            var dashboard=await ReadSuccessAsync(await client.GetAsync($"/dashboard/executive/{section}?branchId={branchId}"),"dashboard "+section);
            Assert.Equal(section,dashboard.GetProperty("section").GetString());
            Assert.Equal(1,dashboard.GetProperty("branchCount").GetInt32());
            Assert.NotEmpty(dashboard.GetProperty("metrics").EnumerateArray());
            if(section=="comercial")
                Assert.Equal(180m,dashboard.GetProperty("metrics").EnumerateArray().Single(m=>m.GetProperty("key").GetString()=="revenue").GetProperty("value").GetDecimal());
            if(section=="estoque")
            {
                var metrics=dashboard.GetProperty("metrics").EnumerateArray().ToDictionary(m=>m.GetProperty("key").GetString()!,m=>m.GetProperty("value"));
                Assert.Equal(100m,metrics["physical"].GetDecimal());
                Assert.Equal(65m,metrics["available"].GetDecimal());
                Assert.Equal(10m,metrics["reserved"].GetDecimal());
            }
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"/dashboard/executive/{section}?branchId={otherBranch}")).StatusCode);
        }
        await ReadSuccessAsync(await client.PostAsJsonAsync($"/sales/{saleId}/cancel",
            new { reason = "P0 integration test" }), "cancel");
        using (var db = CreateContext())
        {
            Assert.Equal("cancelled", (await db.Sales.SingleAsync(s => s.Id == saleId)).Status);
            Assert.Equal(0m,await db.CashMovements.Where(m=>m.CorrelationId==saleId).SumAsync(m=>m.Amount));
            Assert.Equal(1m,(await db.StockBalances.SingleAsync(s=>s.ProductId==productId&&s.WarehouseId==warehouseId)).PhysicalQuantity);
            Assert.Equal(1m,(await db.StockBalances.SingleAsync(s=>s.ProductId==productId&&s.WarehouseId==secondWarehouseId)).PhysicalQuantity);
            Assert.Equal(2,await db.StockMovements.CountAsync(m=>m.ReferenceId==saleId&&m.ReversalOfMovementId!=null));
        }
    }
}
