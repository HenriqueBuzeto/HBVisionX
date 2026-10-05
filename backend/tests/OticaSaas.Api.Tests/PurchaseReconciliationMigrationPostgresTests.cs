using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationMigrationPostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task TestMigration_Upgrade_And_Downgrade_Postgres()
        {
            using var db = CreateContext();
            var migrator = db.Database.GetInfrastructure().GetRequiredService<IMigrator>();
            
            // 1. Rollback to the previous migration
            await migrator.MigrateAsync("20260803100500_AddSupplierInvoiceImportJobLeaseFields");
            
            // 2. Upgrade to our AddPurchaseReconciliationPhase4_1 migration
            await migrator.MigrateAsync("20260804180540_AddPurchaseReconciliationPhase4_1");
            
            // 3. Rollback to the previous migration again
            await migrator.MigrateAsync("20260803100500_AddSupplierInvoiceImportJobLeaseFields");
            
            // 4. Finally apply all migrations to latest state
            await migrator.MigrateAsync();
        }
    }
}
