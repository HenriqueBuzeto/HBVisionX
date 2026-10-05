using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public class PurchaseReceiptNumberGenerator : IPurchaseReceiptNumberGenerator
{
    private readonly AppDbContext _context;

    public PurchaseReceiptNumberGenerator(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> GenerateReceiptNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken)
    {
        var sql = @"
            INSERT INTO purchase_receipt_sequences (tenant_id, branch_id, year, last_number)
            VALUES ({0}, {1}, {2}, 1)
            ON CONFLICT (tenant_id, branch_id, year)
            DO UPDATE SET last_number = purchase_receipt_sequences.last_number + 1
            RETURNING last_number;";

        var lastNumber = await _context.Database
            .SqlQueryRaw<int>(sql, tenantId, branchId, year)
            .SingleAsync(cancellationToken);

        return $"REC-{year}-{lastNumber:D6}";
    }
}
