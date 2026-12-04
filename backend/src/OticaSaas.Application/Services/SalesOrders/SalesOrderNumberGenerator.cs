using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.SalesOrders;

public class SalesOrderNumberGenerator : OticaSaas.Application.Common.Interfaces.ISalesOrderNumberGenerator
{
    private readonly OticaSaas.Infrastructure.Persistence.AppDbContext _db;

    public SalesOrderNumberGenerator(OticaSaas.Infrastructure.Persistence.AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        var sql = @"
            INSERT INTO sales_order_sequences (id, tenant_id, branch_id, year, next_number, prefix, created_at, updated_at)
            VALUES (@p0, @p1, @p2, @p3, 2, 'PV', NOW(), NOW())
            ON CONFLICT (branch_id, prefix)
            DO UPDATE SET next_number = sales_order_sequences.next_number + 1, updated_at = NOW()
            RETURNING next_number;
        ";

        var id = Guid.NewGuid();
        var nextNum = 1;
        var connection = _db.Database.GetDbConnection();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = sql;
            var p0 = command.CreateParameter(); p0.ParameterName = "p0"; p0.Value = id; command.Parameters.Add(p0);
            var p1 = command.CreateParameter(); p1.ParameterName = "p1"; p1.Value = tenantId; command.Parameters.Add(p1);
            var p2 = command.CreateParameter(); p2.ParameterName = "p2"; p2.Value = branchId; command.Parameters.Add(p2);
            var p3 = command.CreateParameter(); p3.ParameterName = "p3"; p3.Value = year; command.Parameters.Add(p3);
            
            if (connection.State != System.Data.ConnectionState.Open)
                await connection.OpenAsync(cancellationToken);
                
            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                nextNum = reader.GetInt32(0);
            }
        }
        
        // Since we incremented it, the actual number for this order is (nextNum - 1)
        var currentNum = nextNum - 1;

        return $"PV-{year}-{currentNum:D6}";
    }
}
