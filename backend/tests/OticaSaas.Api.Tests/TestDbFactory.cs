using System;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Api.Tests;

public static class TestDbFactory
{
    public static DiscountResolverTestDbContext CreateContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<DiscountResolverTestDbContext>()
            .UseInMemoryDatabase(databaseName ?? $"testdb_{Guid.NewGuid():N}")
            .EnableSensitiveDataLogging()
            .Options;

        return new DiscountResolverTestDbContext(options);
    }
}
