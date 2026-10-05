using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Returns;

public interface IReturnNumberGenerator
{
    Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken);
}

public class ReturnNumberGenerator : IReturnNumberGenerator
{
    private readonly AppDbContext _db;

    public ReturnNumberGenerator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        var sql = @"
            INSERT INTO ""ReturnSequences"" (""Id"", ""TenantId"", ""BranchId"", ""Year"", ""NextNumber"", ""Prefix"", ""Version"")
            VALUES (@p0, @p1, @p2, @p3, 2, 'RET', 1)
            ON CONFLICT (""TenantId"", ""BranchId"", ""Year"")
            DO UPDATE SET ""NextNumber"" = ""ReturnSequences"".""NextNumber"" + 1
            RETURNING ""NextNumber"";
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
        
        var currentNum = nextNum - 1;
        return $"RET-{year}-{currentNum:D6}";
    }
}
