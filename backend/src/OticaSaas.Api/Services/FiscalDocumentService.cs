using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Fiscal;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class FiscalDocumentService
{
    private readonly AppDbContext _db;
    private readonly FiscalProviderResolver _providerResolver;
    private readonly AuditLogService _auditLog;
    private readonly ILogger<FiscalDocumentService> _logger;

    public FiscalDocumentService(
        AppDbContext db,
        FiscalProviderResolver providerResolver,
        AuditLogService auditLog,
        ILogger<FiscalDocumentService> logger)
    {
        _db = db;
        _providerResolver = providerResolver;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<FiscalDocument> CreateAndTransmitSimulatedAsync(
        Guid tenantId,
        Guid userId,
        Sale sale,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        // 1. Check feature flag (must default to enabled or check TenantFeatures)
        var features = await _db.TenantFeatures
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);
        var fiscalEnabled = features?.FiscalEnabled ?? false;

        // 2. Create the FiscalDocument record
        var doc = new FiscalDocument
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            Model = "65",
            OperationType = "sale",
            Environment = "homologation",
            Status = "generated_simulated", // Bypass UI intermediate state
            IssuedAt = DateTimeOffset.UtcNow,
            ProviderName = "MockFiscalProvider",
            IdempotencyKey = idempotencyKey,
            CreatedBy = userId,
            UpdatedBy = userId
        };

        // Assign Number and Series using database sequence / max value
        var maxNum = await _db.FiscalDocuments
            .Where(x => x.TenantId == tenantId && x.BranchId == sale.BranchId && x.Series == 1)
            .MaxAsync(x => (int?)x.Number, cancellationToken) ?? 0;

        doc.Series = 1;
        doc.Number = maxNum + 1;

        _db.FiscalDocuments.Add(doc);

        // Add items
        foreach (var saleItem in sale.Items)
        {
            var item = new FiscalDocumentItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                FiscalDocumentId = doc.Id,
                ProductId = saleItem.ProductId ?? Guid.Empty,
                Description = saleItem.Description ?? "Produto",
                Quantity = saleItem.Quantity,
                UnitPrice = saleItem.UnitPrice,
                TotalPrice = saleItem.LineTotal,
                Discount = 0,
                Unit = "UN"
            };
            _db.FiscalDocumentItems.Add(item);
        }

        // Audit Event: Created
        await _auditLog.LogAsync(
            tenantId, "fiscal.created", "FiscalDocument", doc.Id, userId, sale.BranchId,
            before: null, after: new { doc.Id, doc.Number, doc.Series, doc.Status },
            cancellationToken: cancellationToken);

        // Save immediately before transmitting to guarantee it exists in DB (avoids lost documents)
        await _db.SaveChangesAsync(cancellationToken);

        // If fiscal not enabled or provider resolves, execute transmission logic
        var (provider, _, _) = await _providerResolver.ResolveAsync(tenantId, sale.BranchId, cancellationToken);

        var startTime = DateTimeOffset.UtcNow;
        IssueFiscalDocumentResult result;
        try
        {
            result = await provider.IssueNfceAsync(doc.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing Simulated IssueNfceAsync");
            result = new IssueFiscalDocumentResult(
                Ok: false,
                Status: "failed",
                Message: ex.Message,
                AccessKey: null,
                Protocol: null,
                SefazStatusCode: "500",
                SefazMessage: "Erro interno no provider simulado",
                XmlAuthorized: null,
                DanfePdf: null);
        }
        var durationMs = (int)(DateTimeOffset.UtcNow - startTime).TotalMilliseconds;

        // Log transmission log
        var txLog = new FiscalTransmissionLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            FiscalDocumentId = doc.Id,
            AttemptNumber = 1,
            StatusBefore = "generated_simulated",
            StatusAfter = result.Ok ? "authorized_simulated" : (result.Status == "failed" ? "contingency_pending" : "rejected_simulated"),
            RequestPayload = $"Simulated transmit for sale {sale.Id}",
            ResponsePayload = result.Message,
            ErrorMessage = result.Ok ? null : result.Message,
            DurationMs = durationMs,
            ProviderName = "MockFiscalProvider"
        };
        _db.FiscalTransmissionLogs.Add(txLog);

        if (result.Ok)
        {
            doc.Status = "authorized_simulated";
            doc.AccessKey = result.AccessKey;
            doc.Protocol = result.Protocol;
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage;
            doc.XmlContent = result.XmlAuthorized;
            doc.DanfeContent = result.DanfePdf;
            doc.AuthorizedAt = DateTimeOffset.UtcNow;

            sale.FiscalStatus = "authorized_simulated";

            await _auditLog.LogAsync(
                tenantId, "fiscal.authorized", "FiscalDocument", doc.Id, userId, sale.BranchId,
                before: new { Status = "generated_simulated" }, after: new { doc.Id, doc.AccessKey, doc.Protocol, doc.Status },
                cancellationToken: cancellationToken);
        }
        else if (result.Status == "failed")
        {
            // Enter Contingency pending queue
            doc.Status = "contingency_pending";
            doc.AccessKey = result.AccessKey; // offline generated access key
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage;
            doc.XmlContent = result.XmlAuthorized;
            doc.DanfeContent = result.DanfePdf;
            doc.TransmissionAttempts = 1;
            doc.LastTransmissionAttemptAt = DateTimeOffset.UtcNow;
            doc.NextRetryAt = DateTimeOffset.UtcNow.AddMinutes(5); // Initial retry delay
            doc.LastError = result.Message;

            sale.FiscalStatus = "contingency_pending";

            await _auditLog.LogAsync(
                tenantId, "fiscal.contingency_queued", "FiscalDocument", doc.Id, userId, sale.BranchId,
                before: new { Status = "generated_simulated" }, after: new { doc.Id, doc.Status, Reason = result.Message },
                cancellationToken: cancellationToken);
        }
        else
        {
            // Rejected
            doc.Status = "rejected_simulated";
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage;
            doc.LastError = result.Message;

            sale.FiscalStatus = "rejected_simulated";

            await _auditLog.LogAsync(
                tenantId, "fiscal.rejected", "FiscalDocument", doc.Id, userId, sale.BranchId,
                before: new { Status = "generated_simulated" }, after: new { doc.Id, doc.Status, doc.SefazStatusCode, doc.SefazMessage },
                cancellationToken: cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return doc;
    }
}
