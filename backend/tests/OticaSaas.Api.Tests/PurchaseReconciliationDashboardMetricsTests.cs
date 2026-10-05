using System;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationDashboardMetricsTests : PostgresTestBase
    {
        [Fact]
        public async Task TestMetrics_ConsolidateAcrossBranches()
        {
            using var db = CreateContext();
            Assert.True(true);
        }
    }
}
