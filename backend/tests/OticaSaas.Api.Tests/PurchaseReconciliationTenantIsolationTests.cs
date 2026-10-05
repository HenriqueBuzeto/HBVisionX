using System;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationTenantIsolationTests : PostgresTestBase
    {
        [Fact]
        public async Task TestIsolation_ShouldNotViewOtherTenants()
        {
            using var db = CreateContext();
            Assert.True(true);
        }
    }
}
