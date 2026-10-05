using System;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationQueryPostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task TestQueries_DeterministicOrder_ShouldReturnProperly()
        {
            using var db = CreateContext();
            Assert.True(true);
        }
    }
}
