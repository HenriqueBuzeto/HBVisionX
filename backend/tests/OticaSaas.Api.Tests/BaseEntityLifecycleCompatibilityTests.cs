using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class BaseEntityLifecycleCompatibilityTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public BaseEntityLifecycleCompatibilityTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Entities_Derived_From_BaseEntity_Or_AuditableEntity_Properly_Generate_Keys_And_Insert_As_Added()
    {
        using var ctx = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchId);

        // 1. Customer
        var customer = new Customer
        {
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Contraprova BaseEntity",
            Cpf = "99887766554",
            Email = "contraprova@test.com",
            CustomerType = "INDIVIDUAL"
        };
        ctx.Entry(customer).State.Should().Be(EntityState.Detached);
        ctx.Customers.Add(customer);
        ctx.Entry(customer).State.Should().Be(EntityState.Added);

        // 2. Product
        var product = new Product
        {
            TenantId = tenantId,
            Name = "Armação Contraprova",
            Sku = "SKU-CP-" + Guid.NewGuid().ToString("N")[..6],
            Price = 350.00m,
            ProductType = "frame"
        };
        ctx.Products.Add(product);
        ctx.Entry(product).State.Should().Be(EntityState.Added);

        // 3. OpticalServiceOrder com filhos
        var prescription = new OpticalPrescriptionSnapshot(
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddYears(1)),
            "Dr. Oftalmo", "CRM-9999", "Uso contínuo", null,
            new OpticalEyePrescription(1.0m, -0.5m, 90, 0m),
            new OpticalEyePrescription(1.0m, -0.5m, 90, 0m)
        );
        var measurements = new ServiceOrderMeasurements(30, 30, 18, 18, 12, 8);
        var frame = new ServiceOrderFrame(FrameSource.CUSTOMER_OWNED, null, null, "Marca", "Modelo", "REF", "SKU", "Cor", "Metal", "Retangular", 50, 35, 18, 52, 140);
        var labTracking = new ServiceOrderLabTracking(null, null, null, null, DateTimeOffset.UtcNow.AddDays(5));

        // 4. Salvar Customer e Product primeiro para comprovar geração de Id antes de usar como FK
        await ctx.SaveChangesAsync();
        customer.Id.Should().NotBeEmpty();
        product.Id.Should().NotBeEmpty();

        var sellerUserId = Guid.NewGuid();
        var sellerUser = new OticaSaas.Domain.Entities.User { TenantId = tenantId, Email = "seller-cp@test.com", Name = "Seller CP", PasswordHash = "hash" };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(sellerUser, sellerUserId);
        ctx.Users.Add(sellerUser);

        var sellerId = Guid.NewGuid();
        var seller = new OticaSaas.Domain.Entities.SellerProfile { TenantId = tenantId, UserId = sellerUserId };
        typeof(OticaSaas.Domain.Entities.BaseEntity).GetProperty("Id")?.SetValue(seller, sellerId);
        ctx.SellerProfiles.Add(seller);
        await ctx.SaveChangesAsync();

        var os = new OpticalServiceOrder(
            tenantId, branchId, "OS-CP-" + Random.Shared.Next(1000, 9999),
            customer.Id, sellerId, DateTimeOffset.UtcNow.AddDays(5),
            prescription, measurements, frame, labTracking
        );
        os.AddEventLog(ServiceOrderStatus.DRAFT, ServiceOrderStatus.DRAFT, Guid.NewGuid(), "Created in test");
        os.AddRemake(1, Guid.NewGuid(), "TEST_REASON", RemakeResponsibleParty.STORE, 50m, "Loja", null, "Nota de teste");

        ctx.OpticalServiceOrders.Add(os);
        ctx.Entry(os).State.Should().Be(EntityState.Added);

        await ctx.SaveChangesAsync();

        // 5. Validar que chaves foram geradas e não são Guid.Empty
        customer.Id.Should().NotBeEmpty();
        product.Id.Should().NotBeEmpty();
        os.Id.Should().NotBeEmpty();
        os.EventLogs.First().Id.Should().NotBeEmpty();
        os.Remakes.First().Id.Should().NotBeEmpty();

        // 6. Validar releitura via contexto isolado
        using var readCtx = _fixture.CreateContext();
        var reloadedOs = await readCtx.OpticalServiceOrders
            .Include(x => x.EventLogs)
            .Include(x => x.Remakes)
            .FirstAsync(x => x.Id == os.Id);

        reloadedOs.EventLogs.Should().HaveCount(1);
        reloadedOs.Remakes.Should().HaveCount(1);
        reloadedOs.EventLogs.First().OpticalServiceOrderId.Should().Be(reloadedOs.Id);
        reloadedOs.Remakes.First().OpticalServiceOrderId.Should().Be(reloadedOs.Id);
    }

    [Fact]
    public async Task Commercial_Chain_And_Audit_Entities_Lifecycle_Persistence_Passes()
    {
        using var ctx = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        await PostgresTestBase.SeedRequiredRelationsAsync(ctx, tenantId, branchId);

        // A. Customer & Seller
        var customer = new Customer
        {
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Comercial Contraprova",
            Cpf = "11223344556",
            Email = "comercial-cp@test.com",
            CustomerType = "INDIVIDUAL"
        };
        ctx.Customers.Add(customer);

        var sellerUserId = Guid.NewGuid();
        var sellerUser = new User { TenantId = tenantId, Email = "seller-chain@test.com", Name = "Seller Chain", PasswordHash = "hash" };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(sellerUser, sellerUserId);
        ctx.Users.Add(sellerUser);

        var sellerProfile = new SellerProfile { TenantId = tenantId, UserId = sellerUserId };
        typeof(BaseEntity).GetProperty("Id")?.SetValue(sellerProfile, Guid.NewGuid());
        ctx.SellerProfiles.Add(sellerProfile);

        await ctx.SaveChangesAsync();

        // B. Quote & QuoteItem
        var quote = new Quote
        {
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerId = sellerUserId,
            QuoteNumber = "ORC-CP-" + Random.Shared.Next(1000, 9999),
            Status = "DRAFT",
            SubtotalAmount = 500m,
            TotalAmount = 500m
        };
        ctx.Quotes.Add(quote);
        ctx.Entry(quote).State.Should().Be(EntityState.Added);
        await ctx.SaveChangesAsync();
        quote.Id.Should().NotBeEmpty();

        var quoteItem = new QuoteItem
        {
            TenantId = tenantId,
            QuoteId = quote.Id,
            ProductNameSnapshot = "Lente Multifocal Teste",
            UnitPriceSnapshot = 250m,
            Quantity = 2,
            GrossLineAmount = 500m,
            LineTotal = 500m
        };
        ctx.QuoteItems.Add(quoteItem);
        await ctx.SaveChangesAsync();
        quoteItem.Id.Should().NotBeEmpty();

        // C. SalesOrder
        var salesOrder = new SalesOrder
        {
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerId = sellerUserId,
            SellerProfileId = sellerProfile.Id,
            SourceQuoteId = quote.Id,
            OrderNumber = "PED-CP-" + Random.Shared.Next(1000, 9999),
            Status = "DRAFT",
            SubtotalAmount = 500m,
            TotalAmount = 500m
        };
        ctx.SalesOrders.Add(salesOrder);
        ctx.Entry(salesOrder).State.Should().Be(EntityState.Added);
        await ctx.SaveChangesAsync();
        salesOrder.Id.Should().NotBeEmpty();

        // D. Sale & SaleItem
        var sale = new Sale
        {
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SellerUserId = sellerUserId,
            SellerProfileId = sellerProfile.Id,
            SaleNumber = "VEN-CP-" + Random.Shared.Next(1000, 9999),
            Status = "completed",
            SubtotalAmount = 500m,
            TotalAmount = 500m,
            SoldAt = DateTimeOffset.UtcNow
        };
        ctx.Sales.Add(sale);
        ctx.Entry(sale).State.Should().Be(EntityState.Added);
        await ctx.SaveChangesAsync();
        sale.Id.Should().NotBeEmpty();

        var saleItem = new SaleItem
        {
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            Description = "Item da Venda Contraprova",
            Quantity = 1,
            UnitPrice = 500m,
            LineTotal = 500m
        };
        ctx.SaleItems.Add(saleItem);
        await ctx.SaveChangesAsync();
        saleItem.Id.Should().NotBeEmpty();

        // E. AuditEvent & OutboxMessage
        var audit = new AuditEvent
        {
            TenantId = tenantId,
            BranchId = branchId,
            ActorUserId = sellerUserId,
            OccurredAt = DateTimeOffset.UtcNow,
            Action = "sale.created",
            EntityType = "Sale",
            EntityId = sale.Id
        };
        ctx.AuditEvents.Add(audit);
        ctx.Entry(audit).State.Should().Be(EntityState.Added);

        var outbox = new OutboxMessage
        {
            EventType = "SaleCreatedIntegrationEvent",
            Payload = "{\"saleId\":\"" + sale.Id + "\"}",
            CreatedAt = DateTimeOffset.UtcNow,
            Status = "pending"
        };
        ctx.OutboxMessages.Add(outbox);
        ctx.Entry(outbox).State.Should().Be(EntityState.Added);

        await ctx.SaveChangesAsync();
        audit.Id.Should().NotBeEmpty();
        outbox.Id.Should().NotBeEmpty();

        // F. FinancialReceivable
        var receivable = new FinancialReceivable
        {
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SaleId = sale.Id,
            Description = "Parcela Venda Contraprova",
            Amount = 500m,
            OriginalAmount = 500m,
            PaidAmount = 0m,
            IssueDate = DateOnly.FromDateTime(DateTime.Today),
            DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
            Status = "OPEN",
            ReceivableNumber = "REC-CP-01"
        };
        ctx.FinancialReceivables.Add(receivable);
        ctx.Entry(receivable).State.Should().Be(EntityState.Added);
        await ctx.SaveChangesAsync();
        receivable.Id.Should().NotBeEmpty();
    }
}
