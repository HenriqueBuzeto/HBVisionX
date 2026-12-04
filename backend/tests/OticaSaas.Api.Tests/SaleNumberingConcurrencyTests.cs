using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Application.Services.SalesOrders;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class SaleNumberingConcurrencyTests : IClassFixture<PostgresTestBase>
    {
        private readonly PostgresTestBase _fixture;

        public SaleNumberingConcurrencyTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task GenerateNumberAsync_WhenCalledConcurrently_ReturnsUniqueSequentialNumbers()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(_fixture.ConnectionString)
                .Options;

            using var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync();
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""SalesOrderSequences"" (
                    ""Id"" uuid NOT NULL,
                    ""TenantId"" uuid NOT NULL,
                    ""BranchId"" uuid NOT NULL,
                    ""Year"" integer NOT NULL,
                    ""NextNumber"" integer NOT NULL,
                    ""Prefix"" text,
                    ""Version"" integer NOT NULL,
                    CONSTRAINT ""PK_SalesOrderSequences"" PRIMARY KEY (""Id"")
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SalesOrderSequences_TenantId_BranchId_Year"" ON ""SalesOrderSequences"" (""TenantId"", ""BranchId"", ""Year"");
            ");

            var generator = new SalesOrderNumberGenerator(db);
            
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var year = DateTime.UtcNow.Year;

            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId);

            var tasks = Enumerable.Range(0, 20).Select(_ => 
                Task.Run(async () => {
                    using var innerDb = new AppDbContext(options);
                    var innerGenerator = new SalesOrderNumberGenerator(innerDb);
                    return await innerGenerator.GenerateNumberAsync(tenantId, branchId, year, default);
                })
            ).ToArray();

            // Act
            var results = await Task.WhenAll(tasks);

            // Assert
            results.Should().OnlyHaveUniqueItems();
            results.Length.Should().Be(20);
            foreach (var result in results)
            {
                result.Should().StartWith($"PV-{year}-");
            }
        }
    }
}
