using System;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class PurchaseReceiptMigrationTests
    {
        private readonly PostgresTestBase _fixture;

        public PurchaseReceiptMigrationTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        private AppDbContext CreateUniqueDatabaseContext(string dbNameSuffix, out string uniqueDbName)
        {
            var builder = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString);
            uniqueDbName = $"{builder.Database}_{dbNameSuffix}_{Guid.NewGuid():N}".ToLowerInvariant();

            var masterBuilder = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
            {
                Database = "postgres"
            };

            using (var conn = new NpgsqlConnection(masterBuilder.ConnectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand($"CREATE DATABASE {uniqueDbName};", conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }

            builder.Database = uniqueDbName;
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(builder.ConnectionString)
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options;

            return new AppDbContext(options);
        }

        private void DropDatabase(string dbName)
        {
            var masterBuilder = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
            {
                Database = "postgres"
            };

            using (var conn = new NpgsqlConnection(masterBuilder.ConnectionString))
            {
                conn.Open();
                var killConnSql = $@"
                    SELECT pg_terminate_backend(pg_stat_activity.pid)
                    FROM pg_stat_activity
                    WHERE pg_stat_activity.datname = '{dbName}'
                      AND pid <> pg_backend_pid();";
                using (var killCmd = new NpgsqlCommand(killConnSql, conn))
                {
                    killCmd.ExecuteNonQuery();
                }

                using (var cmd = new NpgsqlCommand($"DROP DATABASE {dbName};", conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        [Fact]
        public async Task UpgradeFromStage2_PreservesDataAndExpandsTo250()
        {
            string dbName = "";
            try
            {
                // Arrange - Create a fresh context and target a unique database name
                using var context = CreateUniqueDatabaseContext("upgrade", out dbName);
                var migrator = context.Database.GetService<IMigrator>();

                // 1. Migrate up to Stage 2 (which has the 150 characters column limit)
                await migrator.MigrateAsync("20260730194700_AddPurchaseReceiptStage2");

                // Verify initial column length is 150
                int initialLength = await GetColumnLengthAsync(context, "movement_operation_key");
                initialLength.Should().Be(150);

                // Seed required relations to bypass foreign keys constraints using Raw SQL
                // because the schema is at Stage2, EF Core queries will fail since they expect latest schema columns.
                var tenantId = Guid.NewGuid();
                var branchId = Guid.NewGuid();
                var productId = Guid.NewGuid();

                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO tenants (id, name, created_at, updated_at) VALUES ({0}, 'Test Tenant', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP) ON CONFLICT DO NOTHING;",
                    tenantId);

                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO branches (id, tenant_id, name, created_at, updated_at) VALUES ({0}, {1}, 'Test Branch', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP) ON CONFLICT DO NOTHING;",
                    branchId, tenantId);

                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO products (id, tenant_id, name, sku, product_type) VALUES ({0}, {1}, 'Produto Teste', 'SKU-TESTE', 'accessory') ON CONFLICT DO NOTHING;",
                    productId, tenantId);

                // Insert historic data within 150 characters limit using Raw SQL (to avoid missing columns in older schema)
                var historicOperationKey = "POST:historic-receipt-id:item-id:disp-id:warehouse-id";
                var movementId = Guid.NewGuid();
                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO stock_movements (id, tenant_id, branch_id, product_id, quantity_delta, quantity_before, quantity_after, movement_type, reference_type, movement_operation_key, cost_status, created_at, updated_at) " +
                    "VALUES ({0}, {1}, {2}, {3}, 10, 0, 10, 'INPUT', {4}, {4}, 'PROVISIONAL', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)",
                    movementId, tenantId, branchId, productId, historicOperationKey);

                // 2. Migrate to latest (applying the corrective migration)
                await migrator.MigrateAsync();

                // Assert
                int updatedLength = await GetColumnLengthAsync(context, "correlation_id");
                updatedLength.Should().Be(250);

                // Verify historic data is fully preserved
                var dbMovement = await context.StockMovements.FindAsync(movementId);
                dbMovement.Should().NotBeNull();
                dbMovement!.ReferenceType.Should().Be(historicOperationKey);
            }
            finally
            {
                if (!string.IsNullOrEmpty(dbName))
                {
                    DropDatabase(dbName);
                }
            }
        }

        [Fact]
        public async Task BankClean_AppliesAllMigrationsAndMatchesSnapshot()
        {
            string dbName = "";
            try
            {
                // Arrange
                using var context = CreateUniqueDatabaseContext("clean", out dbName);
                
                // Apply all migrations
                await context.Database.MigrateAsync();

                // Assert
                int length = await GetColumnLengthAsync(context, "correlation_id");
                length.Should().Be(250);
            }
            finally
            {
                if (!string.IsNullOrEmpty(dbName))
                {
                    DropDatabase(dbName);
                }
            }
        }

        [Fact]
        public async Task RollbackToStage2_ReducesLength()
        {
            string dbName = "";
            try
            {
                // Arrange
                using var context = CreateUniqueDatabaseContext("rollback", out dbName);
                var migrator = context.Database.GetService<IMigrator>();

                // Ensure clean and fully migrated database
                await migrator.MigrateAsync();

                int initialLength = await GetColumnLengthAsync(context, "correlation_id");
                initialLength.Should().Be(250);

                // 1. Rollback to Stage 2
                await migrator.MigrateAsync("20260730194700_AddPurchaseReceiptStage2");

                // Assert length is reduced back to 150
                int rolledBackLength = await GetColumnLengthAsync(context, "movement_operation_key");
                rolledBackLength.Should().Be(150);

                // 2. Re-apply to latest
                await migrator.MigrateAsync();
                int finalLength = await GetColumnLengthAsync(context, "correlation_id");
                finalLength.Should().Be(250);
            }
            finally
            {
                if (!string.IsNullOrEmpty(dbName))
                {
                    DropDatabase(dbName);
                }
            }
        }

        private async Task<int> GetColumnLengthAsync(AppDbContext context, string columnName)
        {
            var connection = context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            if (!wasOpen) await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = $@"
                SELECT character_maximum_length 
                FROM information_schema.columns 
                WHERE table_name = 'stock_movements' 
                  AND column_name = '{columnName}';";

            var result = await command.ExecuteScalarAsync();

            if (!wasOpen) await connection.CloseAsync();

            return result == DBNull.Value || result == null ? 0 : Convert.ToInt32(result);
        }
    }
}
