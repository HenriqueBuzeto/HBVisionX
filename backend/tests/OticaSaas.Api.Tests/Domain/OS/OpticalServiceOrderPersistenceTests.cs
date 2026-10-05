using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Services.OS;
using OticaSaas.Domain.Services.OS;

namespace OticaSaas.Api.Tests.Domain.OS;

public class OpticalServiceOrderPersistenceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;
    private readonly IOpticalServiceOrderTransitionPolicy _policy = new OpticalServiceOrderTransitionPolicy();

    public OpticalServiceOrderPersistenceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task NumberGenerator_Provides_Unique_Numbers_Concurrency()
    {
        using var context = _fixture.CreateContext();
        
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var year = 2026;

        var tasks = new Task<string>[50];
        for (int i = 0; i < 50; i++)
        {
            var ctx = _fixture.CreateContext();
            var gen = new OpticalServiceOrderNumberGenerator(ctx);
            tasks[i] = gen.GenerateNextNumberAsync(tenantId, branchId, year).ContinueWith(t => { ctx.Dispose(); return t.Result; });
        }

        var results = await Task.WhenAll(tasks);
        
        Assert.Equal(50, results.Distinct().Count());
        Assert.Contains("OS-2026-000001", results);
    }

    [Fact]
    public async Task Can_Save_And_Reload_Full_Aggregate()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        
        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        
        var customerId = Guid.NewGuid();
        var customer = new Customer { TenantId = tenantId, OriginBranchId = branchId, Name = "John Doe", Cpf = "12345678901", Email = "john@example.com", Phone = "123456789", CustomerType = "INDIVIDUAL" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(customer, customerId);
        context.Customers.Add(customer);
        
        var rxSnapshot = new OpticalPrescriptionSnapshot(
            null, null, "Dr. Smith", "CRM 1234", null, null,
            new OpticalEyePrescription(-1.0m, -0.5m, 180, 0),
            new OpticalEyePrescription(-1.25m, 0, null, 0)
        );        var sellerUserId = Guid.NewGuid();
        var sellerUser = new OticaSaas.Domain.Entities.User { TenantId = tenantId, Email = "seller@test.com", Name = "Seller", PasswordHash = "hash" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(sellerUser, sellerUserId);
        context.Users.Add(sellerUser);

        var sellerId = Guid.NewGuid();
        var seller = new OticaSaas.Domain.Entities.SellerProfile { TenantId = tenantId, UserId = sellerUserId };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
        context.SellerProfiles.Add(seller);

        var os = new OpticalServiceOrder(
            tenantId, 
            branchId, 
            "OS-2026-000999",
            customerId,
            sellerId,
            DateTimeOffset.UtcNow.AddDays(7),
            rxSnapshot,
            new ServiceOrderMeasurements(32m, 32m, 64m, null, null, null),
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );

        os.AddEventLog(ServiceOrderStatus.DRAFT, ServiceOrderStatus.DRAFT, Guid.NewGuid(), "Created");
        os.Lenses.Add(new ServiceOrderLensSpecification(os.Id, LensEye.RIGHT, null, null, "Desc", "Manufacturer", "Line", "Design", "Vision", "Mat", "Refractive", "Treat", false, "", false, "Col", 65m, ""));

        context.OpticalServiceOrders.Add(os);
        await context.SaveChangesAsync();

        using var readContext = _fixture.CreateContext();
        var loaded = await readContext.OpticalServiceOrders
            .Include(x => x.EventLogs)
            .Include(x => x.Lenses)
            .FirstOrDefaultAsync(x => x.Id == os.Id);

        Assert.NotNull(loaded);
        Assert.Single(loaded.EventLogs);
        Assert.Single(loaded.Lenses);
        Assert.Equal(-1.0m, loaded.PrescriptionSnapshot.RightEye.Sphere);
        Assert.Equal("Dr. Smith", loaded.PrescriptionSnapshot.PrescriberName);
    }

    [Fact]
    public async Task Concurrency_Check_Throws_On_Stale_Version()
    {
        var osId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        
        using (var context = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
            
            var customer = new Customer { TenantId = tenantId, OriginBranchId = branchId, Name = "John Doe", Cpf = "12345678901", Email = "john@example.com", Phone = "123456789", CustomerType = "INDIVIDUAL" };
            typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(customer, customerId);
            context.Customers.Add(customer);
            var sellerUserId = Guid.NewGuid();
            var sellerUser = new OticaSaas.Domain.Entities.User { TenantId = tenantId, Email = "seller@test.com", Name = "Seller", PasswordHash = "hash" };
            typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(sellerUser, sellerUserId);
            context.Users.Add(sellerUser);

            var sellerId = Guid.NewGuid();
            var seller = new OticaSaas.Domain.Entities.SellerProfile { TenantId = tenantId, UserId = sellerUserId };
            typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
            context.SellerProfiles.Add(seller);
            
            var rxSnapshot = new OpticalPrescriptionSnapshot(null, null, null, null, null, null, new OpticalEyePrescription(0, 0, null, 0), new OpticalEyePrescription(0, 0, null, 0));
            var os = new OpticalServiceOrder(tenantId, branchId, "OS-CONC", customerId, sellerId, DateTimeOffset.UtcNow.AddDays(7), rxSnapshot, 
                new ServiceOrderMeasurements(null, null, null, null, null, null), 
                new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null), 
                new ServiceOrderLabTracking(null, null, null, null, null));
            
            context.OpticalServiceOrders.Add(os);
            await context.SaveChangesAsync();
            osId = os.Id;
        }

        using (var contextA = _fixture.CreateContext())
        using (var contextB = _fixture.CreateContext())
        {
            var osA = await contextA.OpticalServiceOrders.FindAsync(osId);
            var osB = await contextB.OpticalServiceOrders.FindAsync(osId);

            osA.TransitionTo(ServiceOrderStatus.AWAITING_FRAME, _policy);
            await contextA.SaveChangesAsync();

            osB.TransitionTo(ServiceOrderStatus.CANCELED, _policy);
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => contextB.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Postgres_Throws_On_Duplicate_Lens_Eye()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var customerId = Guid.NewGuid();
        var customer = new Customer { TenantId = tenantId, OriginBranchId = branchId, Name = "John Doe", Cpf = "12345678901", Email = "john@example.com", Phone = "123456789", CustomerType = "INDIVIDUAL" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(customer, customerId);
        context.Customers.Add(customer);

        var sellerId = Guid.NewGuid();
        var seller = new OticaSaas.Domain.Entities.SellerProfile { TenantId = tenantId, UserId = Guid.NewGuid() };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
        context.SellerProfiles.Add(seller);

        var rxSnapshot = new OpticalPrescriptionSnapshot(null, null, null, null, null, null, new OpticalEyePrescription(0, 0, null, 0), new OpticalEyePrescription(0, 0, null, 0));
        var os = new OpticalServiceOrder(tenantId, branchId, "OS-DUP", customerId, sellerId, DateTimeOffset.UtcNow.AddDays(7), rxSnapshot, 
            new ServiceOrderMeasurements(null, null, null, null, null, null), 
            new ServiceOrderFrame(FrameSource.EXTERNAL, null, null, null, null, null, null, null, null, null, null, null, null, null, null), 
            new ServiceOrderLabTracking(null, null, null, null, null));

        os.Lenses.Add(new ServiceOrderLensSpecification(os.Id, LensEye.RIGHT, null, null, "R1", "", "", "", "", "", "", "", false, "", false, "", null, ""));
        os.Lenses.Add(new ServiceOrderLensSpecification(os.Id, LensEye.RIGHT, null, null, "R2", "", "", "", "", "", "", "", false, "", false, "", null, ""));

        context.OpticalServiceOrders.Add(os);
        
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public void Axis_Is_Required_When_Cylinder_Not_Zero()
    {
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(-1.0m, -0.5m, null, 0));
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(-1.0m, -0.5m, 0, 0));
    }

    [Fact]
    public void Axis_Must_Be_Null_When_Cylinder_Is_Zero()
    {
        Assert.Throws<ArgumentException>(() => new OpticalEyePrescription(-1.0m, 0, 180, 0));
    }

    [Fact]
    public async Task Can_Save_And_Reload_ServiceOrder_With_Commercial_Items_And_Snapshot()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        
        var frameProductId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, productId: frameProductId);
        
        var customerId = Guid.NewGuid();
        var customer = new Customer { TenantId = tenantId, OriginBranchId = branchId, Name = "Maria Silva", Cpf = "98765432100", Email = "maria@example.com", Phone = "11999999999", CustomerType = "INDIVIDUAL" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(customer, customerId);
        context.Customers.Add(customer);
        
        var sellerUserId = Guid.NewGuid();
        var sellerUser = new OticaSaas.Domain.Entities.User { TenantId = tenantId, Email = "vendedor@test.com", Name = "Vendedor Teste", PasswordHash = "hash" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(sellerUser, sellerUserId);
        context.Users.Add(sellerUser);

        var sellerId = Guid.NewGuid();
        var seller = new OticaSaas.Domain.Entities.SellerProfile { TenantId = tenantId, UserId = sellerUserId };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
        context.SellerProfiles.Add(seller);

        var rxSnapshot = new OpticalPrescriptionSnapshot(null, null, "Dr. Ana", "CRM 999", null, null, new OpticalEyePrescription(-2m, 0, null, 0), new OpticalEyePrescription(-2m, 0, null, 0));
        var os = new OpticalServiceOrder(
            tenantId, branchId, $"OS-{Guid.NewGuid():N}", customerId, sellerId, DateTimeOffset.UtcNow.AddDays(5), rxSnapshot,
            new ServiceOrderMeasurements(30m, 30m, 60m, null, null, null),
            new ServiceOrderFrame(FrameSource.CATALOG, frameProductId, null, "Ray-Ban", "RB5154", "REF-001", "SKU-FRAME-1", "Preto", "Acetato", "Retangular", 51m, 38m, 20m, 54m, 145m),
            new ServiceOrderLabTracking(null, null, null, null, null)
        );

        os.UpdateCommercialSnapshot(grossAmount: 2000m, discountAmount: 200m, netAmount: 1800m, agreementId: null, agreementNameSnapshot: "Convênio Empresa X", agreementRuleSnapshot: "10% desconto");

        var itemFrame = new ServiceOrderItem(tenantId, os.Id, ServiceOrderItemType.FRAME, "Armação Ray-Ban RB5154", 1, 500m, 50m, 0, null, null, "SKU-FRAME-1", "Ray-Ban", null, null, 0, null, true, null);
        var itemLensRight = new ServiceOrderItem(tenantId, os.Id, ServiceOrderItemType.LENS_RIGHT, "Lente Varilux OD", 1, 650m, 75m, 0, null, null, "SKU-LENS-OD", "Essilor", LensEye.RIGHT, null, 0, null, false, null);
        var itemLensLeft = new ServiceOrderItem(tenantId, os.Id, ServiceOrderItemType.LENS_LEFT, "Lente Varilux OE", 1, 650m, 75m, 0, null, null, "SKU-LENS-OE", "Essilor", LensEye.LEFT, null, 0, null, false, null);
        var itemTreatment = new ServiceOrderItem(tenantId, os.Id, ServiceOrderItemType.LENS_TREATMENT_RIGHT, "Tratamento Crizal Sapphire OD", 1, 200m, 0, 0, null, null, "SKU-TREAT-OD", "Essilor", LensEye.RIGHT, null, 0, null, false, null);

        os.Items.Add(itemFrame);
        os.Items.Add(itemLensRight);
        os.Items.Add(itemLensLeft);
        os.Items.Add(itemTreatment);

        context.OpticalServiceOrders.Add(os);
        await context.SaveChangesAsync();

        using var readContext = _fixture.CreateContext();
        var loaded = await readContext.OpticalServiceOrders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == os.Id);

        Assert.NotNull(loaded);
        Assert.Equal(2000m, loaded.GrossAmount);
        Assert.Equal(1800m, loaded.NetAmount);
        Assert.Equal(2, loaded.CommercialSnapshotVersion);
        Assert.Equal(4, loaded.Items.Count);
        Assert.Contains(loaded.Items, i => i.ItemType == ServiceOrderItemType.FRAME && i.RequiresStockReservation);
        Assert.Contains(loaded.Items, i => i.ItemType == ServiceOrderItemType.LENS_RIGHT && !i.RequiresStockReservation);
    }
}
