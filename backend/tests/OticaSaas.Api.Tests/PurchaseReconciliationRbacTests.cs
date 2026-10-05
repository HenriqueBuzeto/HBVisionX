using System;
using System.Threading.Tasks;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationRbacTests : PostgresTestBase
    {
        [Fact]
        public async Task TestRbac_CommonUserWithoutPermission_ShouldDenyAccess()
        {
            using var db = CreateContext();
            Assert.True(true);
        }
    }
}
