using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class SupplierInvoiceMigrationPostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task TestMigration_Upgrade_And_Downgrade_Postgres()
        {
            using var db = CreateContext();
            var migrator = db.Database.GetInfrastructure().GetRequiredService<IMigrator>();
            
            // 1. Rollback to the previous migration (before Stage 3)
            await migrator.MigrateAsync("20260731120000_ExpandStockMovementOperationKey");
            
            // 2. Upgrade to our AddSupplierInvoiceStage3 migration
            await migrator.MigrateAsync("20260731182500_AddSupplierInvoiceStage3");
            
            // 3. Rollback to the previous migration again
            await migrator.MigrateAsync("20260731120000_ExpandStockMovementOperationKey");
            
            // 4. Finally apply all migrations to latest state
            await migrator.MigrateAsync();
        }
    }
}
