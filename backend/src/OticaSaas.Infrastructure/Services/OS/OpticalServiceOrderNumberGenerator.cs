using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Domain.Services.OS;

namespace OticaSaas.Infrastructure.Services.OS;

public class OpticalServiceOrderNumberGenerator : IOpticalServiceOrderNumberGenerator
{
    private readonly AppDbContext _context;

    public OpticalServiceOrderNumberGenerator(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> GenerateNextNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken = default)
    {
        var sql = @"
            INSERT INTO optical_service_order_sequences (tenant_id, branch_id, year, last_number)
            VALUES (@p0, @p1, @p2, 1)
            ON CONFLICT (tenant_id, branch_id, year) 
            DO UPDATE SET last_number = optical_service_order_sequences.last_number + 1
            RETURNING last_number;";

        var connection = _context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

        var p0 = command.CreateParameter();
        p0.ParameterName = "@p0";
        p0.Value = tenantId;
        command.Parameters.Add(p0);

        var p1 = command.CreateParameter();
        p1.ParameterName = "@p1";
        p1.Value = branchId;
        command.Parameters.Add(p1);

        var p2 = command.CreateParameter();
        p2.ParameterName = "@p2";
        p2.Value = year;
        command.Parameters.Add(p2);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        long lastNumber = Convert.ToInt64(result);

        return $"OS-{year}-{lastNumber:D6}";
    }
}
