using System;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var connectionString = "Host=localhost;Database=otica_db;Username=postgres;Password=postgres";
        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();
        
        using var cmd = new NpgsqlCommand(@"
            SELECT column_name, data_type 
            FROM information_schema.columns 
            WHERE table_name = 'stock_balances'
            ORDER BY ordinal_position;", conn);
            
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Console.WriteLine($"{reader.GetString(0)}: {reader.GetString(1)}");
        }
    }
}
