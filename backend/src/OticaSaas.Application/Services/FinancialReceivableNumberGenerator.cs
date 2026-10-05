using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services;

public class FinancialReceivableNumberGenerator : IFinancialReceivableNumberGenerator
{
    private readonly AppDbContext _db;

    public FinancialReceivableNumberGenerator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        var prefix = "REC";
        var sql = @"
            INSERT INTO financial_receivable_sequences (id, tenant_id, branch_id, year, next_number, prefix, created_at, updated_at)
            VALUES ({0}, {1}, {2}, {3}, 2, {4}, NOW(), NOW())
            ON CONFLICT (tenant_id, branch_id, year)
            DO UPDATE SET next_number = financial_receivable_sequences.next_number + 1, updated_at = NOW()
            RETURNING next_number - 1;";

        if (!_db.Database.IsNpgsql())
        {
            var seq = await _db.FinancialReceivableSequences
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.BranchId == branchId && x.Year == year, cancellationToken);

            if (seq == null)
            {
                seq = new FinancialReceivableSequence
                {
                    TenantId = tenantId,
                    BranchId = branchId,
                    Year = year,
                    NextNumber = 1,
                    Prefix = prefix
                };
                _db.FinancialReceivableSequences.Add(seq);
            }

            var current = seq.NextNumber;
            seq.NextNumber += 1;
            seq.UpdatedAt = DateTimeOffset.UtcNow;

            return $"{seq.Prefix}-{year}-{current:D6}";
        }

        var id = Guid.NewGuid();
        using var command = _db.Database.GetDbConnection().CreateCommand();
        command.CommandText = @"
            INSERT INTO financial_receivable_sequences (id, tenant_id, branch_id, year, next_number, prefix, created_at, updated_at)
            VALUES (@id, @tenantId, @branchId, @year, 2, @prefix, NOW(), NOW())
            ON CONFLICT (tenant_id, branch_id, year)
            DO UPDATE SET next_number = financial_receivable_sequences.next_number + 1, updated_at = NOW()
            RETURNING next_number - 1;";

        var pId = command.CreateParameter(); pId.ParameterName = "@id"; pId.Value = id; command.Parameters.Add(pId);
        var pTenant = command.CreateParameter(); pTenant.ParameterName = "@tenantId"; pTenant.Value = tenantId; command.Parameters.Add(pTenant);
        var pBranch = command.CreateParameter(); pBranch.ParameterName = "@branchId"; pBranch.Value = branchId; command.Parameters.Add(pBranch);
        var pYear = command.CreateParameter(); pYear.ParameterName = "@year"; pYear.Value = year; command.Parameters.Add(pYear);
        var pPrefix = command.CreateParameter(); pPrefix.ParameterName = "@prefix"; pPrefix.Value = prefix; command.Parameters.Add(pPrefix);

        if (command.Connection!.State != System.Data.ConnectionState.Open)
        {
            await command.Connection.OpenAsync(cancellationToken);
        }

        var resultObj = await command.ExecuteScalarAsync(cancellationToken);
        var allocatedNumber = Convert.ToInt32(resultObj);
        return $"{prefix}-{year}-{allocatedNumber:D6}";
    }
}
