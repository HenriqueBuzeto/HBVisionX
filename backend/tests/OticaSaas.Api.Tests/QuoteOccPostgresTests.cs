using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class QuoteOccPostgresTests
{
    private readonly PostgresTestBase _fixture;

    public QuoteOccPostgresTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task UpdateQuote_ConcurrentModification_ThrowsDbUpdateConcurrencyException()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var quoteId = Guid.NewGuid();

        // Seed
        using (var setupContext = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenantId, branchId, null, null);
            
            // Seed User explicitly because SeedRequiredRelationsAsync might not create the specific sellerId
            setupContext.Users.Add(new User
            {
                Id = sellerId,
                TenantId = tenantId,
                Name = "Seller",
                Email = "seller@test.com"
            });
            await setupContext.SaveChangesAsync();

            var initialQuote = new Quote
            {
                Id = quoteId,
                TenantId = tenantId,
                BranchId = branchId,
                SellerId = sellerId,
                QuoteNumber = "TEST-01",
                Status = OticaSaas.Domain.Constants.QuoteStatus.Draft,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            setupContext.Quotes.Add(initialQuote);
            await setupContext.SaveChangesAsync();
        }

        using var contextA = _fixture.CreateContext();
        using var contextB = _fixture.CreateContext();

        var quoteA = await contextA.Quotes.FirstAsync(q => q.Id == quoteId);
        var quoteB = await contextB.Quotes.FirstAsync(q => q.Id == quoteId);

        // User A modifies and saves
        quoteA.Status = OticaSaas.Domain.Constants.QuoteStatus.Open;
        quoteA.Version++; // Explicit increment required for OCC pattern in this app
        await contextA.SaveChangesAsync();

        // User B modifies stale copy and saves
        quoteB.Status = OticaSaas.Domain.Constants.QuoteStatus.Canceled;
        quoteB.Version++; // B increments their stale version
        
        // Assert B fails due to concurrency
        Func<Task> act = async () => await contextB.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }
}
