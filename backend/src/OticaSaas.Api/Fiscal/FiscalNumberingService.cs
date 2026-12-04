using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Fiscal;

public sealed class FiscalNumberingService
{
    private readonly AppDbContext _db;
    private readonly ILogger<FiscalNumberingService> _logger;

    public FiscalNumberingService(AppDbContext db, ILogger<FiscalNumberingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(int Series, int Number)> EnsureNfceNumberAsync(Guid fiscalDocumentId, CancellationToken ct)
    {
        var isRelational = _db.Database.IsRelational();
        await using var tx = isRelational ? await _db.Database.BeginTransactionAsync(ct) : null;

        var doc = await _db.FiscalDocuments
            .FirstOrDefaultAsync(x => x.Id == fiscalDocumentId && x.DeletedAt == null, ct);

        if (doc is null)
            throw new InvalidOperationException("Documento fiscal não encontrado.");

        if (!string.Equals(doc.Model, "65", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Numeração NFC-e suportada apenas para modelo 65.");

        // Idempotência: se já tem número, não consome outro.
        if (doc.Series.HasValue && doc.Number.HasValue)
        {
            if (tx != null) await tx.CommitAsync(ct);
            return (doc.Series.Value, doc.Number.Value);
        }

        var env = string.IsNullOrWhiteSpace(doc.Environment) ? "homologation" : doc.Environment.Trim().ToLowerInvariant();

        // Lock na série fiscal (PostgreSQL) ou busca simples em memória/SQLite
        FiscalSeries? seriesRow;
        if (isRelational)
        {
            var locked = await _db.FiscalSeries
                .FromSqlInterpolated($@"SELECT * FROM fiscal_series
WHERE deleted_at IS NULL
  AND tenant_id = {doc.TenantId}
  AND branch_id = {doc.BranchId}
  AND model = {doc.Model}
  AND environment = {env}
  AND status = 'active'
ORDER BY updated_at DESC
FOR UPDATE
LIMIT 1")
                .ToListAsync(ct);
            seriesRow = locked.FirstOrDefault();
        }
        else
        {
            seriesRow = await _db.FiscalSeries
                .Where(x => x.DeletedAt == null
                    && x.TenantId == doc.TenantId
                    && x.BranchId == doc.BranchId
                    && x.Model == doc.Model
                    && x.Environment == env
                    && x.Status == "active")
                .OrderByDescending(x => x.UpdatedAt)
                .FirstOrDefaultAsync(ct);
        }

        if (seriesRow is null)
            throw new InvalidOperationException("Série fiscal ativa não encontrada para NFC-e.");

        var next = seriesRow.NextNumber;
        if (next <= 0)
            next = 1;

        doc.Series = seriesRow.Series;
        doc.Number = next;
        doc.UpdatedAt = DateTimeOffset.UtcNow;

        seriesRow.NextNumber = next + 1;
        seriesRow.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        _logger.LogInformation("[FiscalNumbering] assigned NFC-e series={Series} number={Number} doc={DocId}", doc.Series, doc.Number, doc.Id);

        return (doc.Series!.Value, doc.Number!.Value);
    }
}
