using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Quotes;

public sealed class QuoteNumberGenerator : IQuoteNumberGenerator
{
    private readonly AppDbContext _db;

    public QuoteNumberGenerator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        // Executa inserção com upsert atômico direto no banco PostgreSQL usando raw SQL
        // para evitar condições de corrida e retornar o número incrementado.
        // The column names might be lowercase depending on EF translation, but we use exact quotes
        var sql = @"
            INSERT INTO quote_sequences (tenant_id, branch_id, year, current_value)
            VALUES ({0}, {1}, {2}, 1)
            ON CONFLICT (tenant_id, branch_id, year) 
            DO UPDATE SET current_value = quote_sequences.current_value + 1
            RETURNING current_value";

        var results = await _db.Database
            .SqlQueryRaw<long>(sql, tenantId, branchId, year)
            .ToListAsync(cancellationToken);
        
        var lastNumber = results.Single();

        return $"ORC-{year}-{lastNumber:D6}";
    }
}
