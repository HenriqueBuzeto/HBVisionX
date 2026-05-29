using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text;

namespace OticaSaas.Api.Fiscal;

public sealed class FiscalFileEnsurer
{
    private readonly AppDbContext _db;
    private readonly FocusNFeGateway _focus;
    private readonly ILogger<FiscalFileEnsurer> _logger;

    public FiscalFileEnsurer(AppDbContext db, FocusNFeGateway focus, ILogger<FiscalFileEnsurer> logger)
    {
        _db = db;
        _focus = focus;
        _logger = logger;
    }

    public async Task EnsureAuthorizedFilesAsync(Guid fiscalDocumentId, CancellationToken ct)
    {
        var doc = await _db.FiscalDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == fiscalDocumentId && x.DeletedAt == null, ct);

        if (doc is null) return;
        if (!string.Equals(doc.Status, "authorized", StringComparison.OrdinalIgnoreCase)) return;

        var hasXml = await _db.FiscalFiles.AsNoTracking().AnyAsync(x => x.TenantId == doc.TenantId && x.DeletedAt == null && x.FiscalDocumentId == doc.Id && x.FileType == "xml_authorized" && x.ContentBase64 != null, ct);
        var hasDanfe = await _db.FiscalFiles.AsNoTracking().AnyAsync(x => x.TenantId == doc.TenantId && x.DeletedAt == null && x.FiscalDocumentId == doc.Id && x.FileType == "danfe_pdf" && x.ContentBase64 != null, ct);

        if (hasXml && hasDanfe) return;

        // Consult + retry a bit because Focus may take a moment to publish file URLs
        var deadline = DateTimeOffset.UtcNow.AddSeconds(15);
        FocusNfeConsultResult? consult = null;
        while (DateTimeOffset.UtcNow < deadline)
        {
            consult = await _focus.ConsultNfceAsync(doc.TenantId, doc.BranchId, doc.Id, ct);
            if ((hasXml || !string.IsNullOrWhiteSpace(consult.XmlUrl)) && (hasDanfe || !string.IsNullOrWhiteSpace(consult.DanfeUrl)))
                break;
            await Task.Delay(800, ct);
        }

        if (consult is null) return;

        if (!hasXml && !string.IsNullOrWhiteSpace(consult.XmlUrl))
        {
            try
            {
                var bytes = await _focus.DownloadAsync(doc.TenantId, doc.BranchId, consult.XmlUrl, ct);
                _db.FiscalFiles.Add(new FiscalFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    FileType = "xml_authorized",
                    StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/authorized.xml",
                    ContentBase64 = Convert.ToBase64String(bytes),
                    HashSha256 = ComputeSha256(bytes),
                    SizeBytes = bytes.Length,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });
                await _db.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[FiscalFileEnsurer] failed to download xml for doc={DocId}", doc.Id);
            }
        }

        if (!hasDanfe && !string.IsNullOrWhiteSpace(consult.DanfeUrl))
        {
            try
            {
                var bytes = await _focus.DownloadAsync(doc.TenantId, doc.BranchId, consult.DanfeUrl, ct);
                _db.FiscalFiles.Add(new FiscalFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    FileType = "danfe_pdf",
                    StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/danfe.pdf",
                    ContentBase64 = Convert.ToBase64String(bytes),
                    HashSha256 = ComputeSha256(bytes),
                    SizeBytes = bytes.Length,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });
                await _db.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[FiscalFileEnsurer] failed to download danfe for doc={DocId}", doc.Id);
            }
        }
    }

    private static string ComputeSha256(byte[] bytes)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
