using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class TempMigrationSync
    {
        [Fact]
        public async Task SyncDatabaseMigrationHistory()
        {
            var connStr = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica";
            using var conn = new NpgsqlConnection(connStr);
            await conn.OpenAsync();
            
            // Insert the out-of-sync migration record with the correct column names (capitalized column names)
            using var cmdInsert = conn.CreateCommand();
            cmdInsert.CommandText = "INSERT INTO \"__ef_migrations_history\" (\"MigrationId\", \"ProductVersion\") VALUES ('20260721162000_AddSaleItemProductVariant', '9.0.0') ON CONFLICT DO NOTHING;";
            await cmdInsert.ExecuteNonQueryAsync();
            
            Console.WriteLine("Sincronizacao efetuada com sucesso!");
        }
    }
}
