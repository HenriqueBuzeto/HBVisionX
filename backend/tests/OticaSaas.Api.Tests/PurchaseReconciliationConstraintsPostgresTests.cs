using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationConstraintsPostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task TestConstraints_NegativeQuantities_ShouldThrow()
        {
            using var db = CreateContext();
            
            // Note: Since this is an integration test, we will attempt to insert invalid data 
            // via raw SQL to test Postgres Constraints directly, or via EF Core.
            
            var sql = @"
                INSERT INTO purchase_reconciliations (
                    id, tenant_id, branch_id, number, status, total_recognized_amount, 
                    total_divergent_amount, total_supplier_amount, created_at, updated_at
                ) VALUES (
                    gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), 'CONF-1', 
                    0, -100.00, 0, 0, NOW(), NOW()
                )";
                
            await Assert.ThrowsAnyAsync<Exception>(async () => 
            {
                await db.Database.ExecuteSqlRawAsync(sql);
            });
        }
    }
}
