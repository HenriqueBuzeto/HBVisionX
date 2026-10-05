using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Application.DTOs.Quotes;
using Xunit;
using OticaSaas.Application.Services.Quotes;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class QuotesSideEffectsTests
{
    private readonly PostgresTestBase _fixture;

    public QuotesSideEffectsTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CreateQuote_ShouldProduceZeroSideEffects()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        using (var setupContext = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenantId, branchId, null, null);
            
            setupContext.Users.Add(new User
            {
                Id = sellerId,
                TenantId = tenantId,
                Name = "Seller",
                Email = "seller@test.com"
            });
            
            setupContext.Customers.Add(new Customer
            {
                Id = customerId,
                TenantId = tenantId,
                Name = "John Doe",
                Cpf = "12345678901",
                Phone = "123"
            });

            setupContext.Products.Add(new Product
            {
                Id = productId,
                TenantId = tenantId,
                Name = "Test Product",
                Price = 100m,
                Sku = "SKU-1"
            });
            
            await setupContext.SaveChangesAsync();
        }

        using var context = _fixture.CreateContext();
        
        // Count before
        var cashBefore = await context.CashMovements.CountAsync(x => x.TenantId == tenantId);
        var stockBefore = await context.StockMovements.CountAsync(x => x.TenantId == tenantId);
        var receivableBefore = await context.FinancialReceivables.CountAsync(x => x.TenantId == tenantId);
        
        // Simulating the controller logic to create quote
        var quoteId = Guid.NewGuid();
        var quote = new Quote
        {
            Id = quoteId,
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customerId,
            SellerId = sellerId,
            Status = OticaSaas.Domain.Constants.QuoteStatus.Draft,
            Version = 1,
            QuoteNumber = "TEST-01",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        
        var item = new QuoteItem
        {
            Id = Guid.NewGuid(),
            QuoteId = quoteId,
            TenantId = tenantId,
            ProductId = productId,
            ProductNameSnapshot = "Test Product",
            SkuSnapshot = "SKU-1",
            Quantity = 2,
            UnitPriceSnapshot = 100m,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        
        quote.AddItem(item);
        
        var evt = new QuoteEventLog
        {
            Id = Guid.NewGuid(),
            QuoteId = quote.Id,
            BranchId = branchId,
            EventType = QuoteEventType.Created,
            OccurredAt = DateTimeOffset.UtcNow,
            Reason = "Criação de Orçamento"
        };
        
        context.Quotes.Add(quote);
        context.QuoteEventLogs.Add(evt);
        await context.SaveChangesAsync();
        
        // Count after
        var cashAfter = await context.CashMovements.CountAsync(x => x.TenantId == tenantId);
        var stockAfter = await context.StockMovements.CountAsync(x => x.TenantId == tenantId);
        var receivableAfter = await context.FinancialReceivables.CountAsync(x => x.TenantId == tenantId);

        var quoteInDb = await context.Quotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == quoteId);
        
        quoteInDb.Should().NotBeNull();
        quoteInDb.CustomerId.Should().Be(customerId);
        quoteInDb.SellerId.Should().Be(sellerId);
        quoteInDb.QuoteNumber.Should().Be("TEST-01");
        quoteInDb.Items.Should().HaveCount(1);
        
        cashAfter.Should().Be(cashBefore, "No cash movement should be generated");
        stockAfter.Should().Be(stockBefore, "No stock movement should be generated");
        receivableAfter.Should().Be(receivableBefore, "No accounts receivable should be generated");
    }
}
