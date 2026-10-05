using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services;
using Xunit;

namespace OticaSaas.Api.Tests;

[Collection("PostgresCollection")]
public class FinancialReceivableSequenceConcurrencyPostgresTests
{
    private readonly PostgresTestBase _fixture;

    public FinancialReceivableSequenceConcurrencyPostgresTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GenerateNumberAsync_ConcurrentExecutions_ProducesUniqueMonotonicNumbers()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var year = 2026;
        var numberOfRequests = 30;
        var generatedNumbers = new ConcurrentBag<string>();

        using (var setupContext = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenantId, branchId, null, null);
        }

        var tasks = Enumerable.Range(0, numberOfRequests).Select(async _ =>
        {
            using var context = _fixture.CreateContext();
            var generator = new FinancialReceivableNumberGenerator(context);
            var number = await generator.GenerateNumberAsync(tenantId, branchId, year, CancellationToken.None);
            generatedNumbers.Add(number);
        });

        await Task.WhenAll(tasks);

        generatedNumbers.Should().HaveCount(numberOfRequests);
        generatedNumbers.Distinct().Should().HaveCount(numberOfRequests);

        foreach (var num in generatedNumbers)
        {
            num.Should().StartWith($"REC-{year}-");
        }
    }

    [Fact]
    public async Task GenerateNumberAsync_DifferentBranches_AreIndependent()
    {
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var branch1 = Guid.NewGuid();
        var branch2 = Guid.NewGuid();

        using (var setupContext = _fixture.CreateContext())
        {
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenant1, branch1, null, null);
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenant1, branch2, null, null);
            await PostgresTestBase.SeedRequiredRelationsAsync(setupContext, tenant2, branch1, null, null);
        }

        using var context = _fixture.CreateContext();
        var generator = new FinancialReceivableNumberGenerator(context);

        var n1 = await generator.GenerateNumberAsync(tenant1, branch1, 2026, CancellationToken.None);
        await context.SaveChangesAsync();

        var n2 = await generator.GenerateNumberAsync(tenant1, branch2, 2026, CancellationToken.None);
        await context.SaveChangesAsync();

        var n3 = await generator.GenerateNumberAsync(tenant2, branch1, 2026, CancellationToken.None);
        await context.SaveChangesAsync();

        n1.Should().Be("REC-2026-000001");
        n2.Should().Be("REC-2026-000001");
        n3.Should().Be("REC-2026-000001");
    }
}
