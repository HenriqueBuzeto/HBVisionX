using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public sealed class PurchaseOrderNumberGenerator : IPurchaseOrderNumberGenerator
{
    private readonly AppDbContext _db;

    public PurchaseOrderNumberGenerator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        // Executa inserção com upsert atômico direto no banco PostgreSQL usando raw SQL
        // para evitar condições de corrida e retornar o número incrementado.
        var sql = @"
            INSERT INTO purchase_order_sequences (""TenantId"", ""BranchId"", ""Year"", ""LastNumber"", ""UpdatedAt"")
            VALUES ({0}, {1}, {2}, 1, now())
            ON CONFLICT (""TenantId"", ""BranchId"", ""Year"") 
            DO UPDATE SET ""LastNumber"" = purchase_order_sequences.""LastNumber"" + 1, ""UpdatedAt"" = now()
            RETURNING ""LastNumber""";

        var lastNumber = await _db.Database
            .SqlQueryRaw<int>(sql, tenantId, branchId, year)
            .SingleAsync(cancellationToken);

        return $"PC-{year}-{lastNumber:D6}";
    }
}
