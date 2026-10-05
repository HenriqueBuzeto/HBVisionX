using System;
using Npgsql;

class Program {
    static void Main() {
        var connString = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica";
        using var conn = new NpgsqlConnection(connString);
        conn.Open();
        
        var sql = @"
            ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS contact jsonb;
            ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS document jsonb;
            ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS address jsonb;
            ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS tags jsonb;
            ALTER TABLE suppliers ADD COLUMN IF NOT EXISTS notes text;
            INSERT INTO ""__EFMigrationsHistory"" (""MigrationId"", ""ProductVersion"") 
            VALUES ('20260821152627_SyncCommercialModules', '8.0.7') 
            ON CONFLICT DO NOTHING;
        ";
        
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
        Console.WriteLine("Patched successfully!");
    }
}
