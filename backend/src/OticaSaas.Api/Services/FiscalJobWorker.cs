using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text;
using OticaSaas.Api.Constants;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Fiscal;
using OticaSaas.Infrastructure.Persistence;
using System.Text.Json;
using OticaSaas.Api.Options;

namespace OticaSaas.Api.Services;

public sealed class FiscalJobWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FiscalJobWorker> _logger;
    private readonly FiscalJobsOptions _options;

    public FiscalJobWorker(IServiceScopeFactory scopeFactory, ILogger<FiscalJobWorker> logger, IOptions<FiscalJobsOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    private static async Task HandleCancelNfceAsync(
        AppDbContext db,
        FocusNFeGateway focus,
        Domain.Entities.FiscalJob job,
        Domain.Entities.FiscalDocument doc,
        CancellationToken ct)
    {
        if (!string.Equals(doc.Model, FiscalDocumentModel.Nfce, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Cancelamento suportado apenas para NFC-e (modelo 65).");

        if (!string.Equals(doc.Status, FiscalDocumentStatus.Authorized.ToString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Somente documentos autorizados podem ser cancelados.");

        if (doc.CancelledAt.HasValue || string.Equals(doc.Status, FiscalDocumentStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Documento já está cancelado.");

        var justificativa = (job.ErrorMessage ?? string.Empty).Trim();
        if (justificativa.Length < FiscalConstants.CancellationJustificationMinLength)
            throw new InvalidOperationException(FiscalErrorMessages.JustificationTooShort);

        if (doc.AuthorizedAt.HasValue)
        {
            var age = DateTimeOffset.UtcNow - doc.AuthorizedAt.Value;
            if (age > TimeSpan.FromHours(FiscalConstants.CancellationDeadlineHours))
                throw new InvalidOperationException(FiscalErrorMessages.CancellationDeadlineExpired);
        }

        // Call Focus cancel
        string cancelResponse;
        try
        {
            cancelResponse = await focus.CancelNfceAsync(doc.TenantId, doc.BranchId, doc.Id, justificativa, ct);
        }
        catch (Exception ex)
        {
            db.FiscalProviderLogs.Add(new Domain.Entities.FiscalProviderLog
            {
                Id = Guid.NewGuid(),
                TenantId = doc.TenantId,
                BranchId = doc.BranchId,
                FiscalDocumentId = doc.Id,
                Provider = "focusnfe",
                Environment = doc.Environment,
                Operation = "cancel_nfce",
                RequestJson = JsonSerializer.Serialize(new { justificativa = "***" }),
                ResponseJson = null,
                HttpStatus = null,
                Success = false,
                ErrorMessage = ex.Message,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(ct);
            throw;
        }

        db.FiscalProviderLogs.Add(new Domain.Entities.FiscalProviderLog
        {
            Id = Guid.NewGuid(),
            TenantId = doc.TenantId,
            BranchId = doc.BranchId,
            FiscalDocumentId = doc.Id,
            Provider = "focusnfe",
            Environment = doc.Environment,
            Operation = "cancel_nfce",
            RequestJson = JsonSerializer.Serialize(new { justificativa = "***" }),
            ResponseJson = cancelResponse,
            HttpStatus = 200,
            Success = true,
            ErrorMessage = null,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });

        // Consult to fetch status/protocol and cancel xml url
        var consult = await focus.ConsultNfceAsync(doc.TenantId, doc.BranchId, doc.Id, ct);

        doc.Status = FiscalDocumentStatus.Cancelled.ToString();
        doc.SefazStatusCode = consult.SefazStatus;
        doc.SefazMessage = consult.SefazMessage;
        doc.Protocol = consult.Protocolo ?? doc.Protocol;
        doc.CancelledAt = DateTimeOffset.UtcNow;
        doc.UpdatedAt = DateTimeOffset.UtcNow;

        db.FiscalEvents.Add(new Domain.Entities.FiscalEvent
        {
            Id = Guid.NewGuid(),
            TenantId = doc.TenantId,
            BranchId = doc.BranchId,
            FiscalDocumentId = doc.Id,
            EventType = "cancel_nfce",
            Status = "success",
            Protocol = consult.Protocolo,
            SefazStatusCode = consult.SefazStatus,
            SefazMessage = consult.SefazMessage,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });

        if (!string.IsNullOrWhiteSpace(consult.CancelXmlUrl))
        {
            try
            {
                var xmlBytes = await focus.DownloadAsync(doc.TenantId, doc.BranchId, consult.CancelXmlUrl, ct);
                db.FiscalFiles.Add(new Domain.Entities.FiscalFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    FileType = "xml_cancelamento",
                    StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/cancelamento.xml",
                    ContentBase64 = Convert.ToBase64String(xmlBytes),
                    HashSha256 = ComputeSha256(xmlBytes),
                    SizeBytes = xmlBytes.Length,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });
            }
            catch
            {
                // Don't fail cancel if download fails; we can re-fetch later.
            }
        }

        await db.SaveChangesAsync(ct);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var workerId = $"fiscal-worker:{Environment.MachineName}:{Guid.NewGuid():N}";
        _logger.LogInformation("[FiscalJobWorker] started {WorkerId}", workerId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOneAsync(workerId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // shutting down
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[FiscalJobWorker] unhandled error");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
        }
    }

    private async Task ProcessOneAsync(string workerId, CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var resolver = scope.ServiceProvider.GetRequiredService<FiscalProviderResolver>();
        var preflight = scope.ServiceProvider.GetRequiredService<FiscalPreflightValidator>();
        var numbering = scope.ServiceProvider.GetRequiredService<FiscalNumberingService>();
        var fileEnsurer = scope.ServiceProvider.GetRequiredService<FiscalFileEnsurer>();
        var focusGateway = scope.ServiceProvider.GetRequiredService<FocusNFeGateway>();

        var now = DateTimeOffset.UtcNow;

        // Lock job row using SKIP LOCKED to avoid duplicates across instances.
        var jobs = await db.FiscalJobs
            .FromSqlInterpolated($@"SELECT * FROM fiscal_jobs
WHERE deleted_at IS NULL
  AND status IN ('pending','retrying')
  AND (next_attempt_at IS NULL OR next_attempt_at <= {now})
ORDER BY created_at
FOR UPDATE SKIP LOCKED
LIMIT 1")
            .ToListAsync(stoppingToken);

        var job = jobs.FirstOrDefault();
        if (job is null) return;

        job.LockedAt = now;
        job.LockedBy = workerId;
        job.Status = FiscalJobStatus.Processing.ToString();
        job.UpdatedAt = now;
        await db.SaveChangesAsync(stoppingToken);

        _logger.LogInformation("[FiscalJobWorker] processing job {JobId} type={Type} doc={DocId}", job.Id, job.Type, job.FiscalDocumentId);

        try
        {
            if (!string.Equals(job.Type, "issue_nfce", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(job.Type, "cancel_nfce", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Tipo de job não suportado: {job.Type}");
            }

            var doc = await db.FiscalDocuments
                .FirstOrDefaultAsync(x => x.Id == job.FiscalDocumentId && x.TenantId == job.TenantId && x.DeletedAt == null, stoppingToken);

            if (doc is null)
            {
                throw new InvalidOperationException("Documento fiscal não encontrado.");
            }

            if (string.Equals(job.Type, "cancel_nfce", StringComparison.OrdinalIgnoreCase))
            {
                await HandleCancelNfceAsync(db, focusGateway, job, doc, stoppingToken);

                job.Status = "success";
                job.ErrorMessage = null;
                job.Attempts += 1;
                job.NextAttemptAt = null;
                job.LockedAt = null;
                job.LockedBy = null;
                job.UpdatedAt = DateTimeOffset.UtcNow;

                await db.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("[FiscalJobWorker] success cancel job {JobId} doc {DocId}", job.Id, doc.Id);
                return;
            }

            // Simula pipeline fiscal para o PDV acompanhar no polling.
            await SetDocStatusAsync(db, doc, "generating_xml", stoppingToken);
            await Task.Delay(700, stoppingToken);

            await SetDocStatusAsync(db, doc, "signed", stoppingToken);
            await Task.Delay(700, stoppingToken);

            await SetDocStatusAsync(db, doc, "transmitting", stoppingToken);
            await Task.Delay(700, stoppingToken);

            var preflightError = await preflight.ValidateIssueNfceAsync(doc, stoppingToken);
            if (preflightError is not null)
            {
                doc.Status = FiscalDocumentStatus.Rejected.ToString();
                doc.SefazStatusCode = $"preflight:{preflightError.Code}";
                doc.SefazMessage = $"{preflightError.UserMessage} Ação: {preflightError.SuggestedAction}";
                doc.UpdatedAt = DateTimeOffset.UtcNow;

                db.FiscalEvents.Add(new Domain.Entities.FiscalEvent
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    EventType = "preflight",
                    Status = FiscalDocumentStatus.Rejected.ToString(),
                    SefazStatusCode = doc.SefazStatusCode,
                    SefazMessage = $"[{preflightError.Category}] field={preflightError.Field} code={preflightError.Code} {preflightError.UserMessage} Ação: {preflightError.SuggestedAction}",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });

                db.FiscalProviderLogs.Add(new Domain.Entities.FiscalProviderLog
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    Provider = "preflight",
                    Environment = doc.Environment,
                    Operation = "preflight",
                    RequestJson = null,
                    ResponseJson = System.Text.Json.JsonSerializer.Serialize(preflightError),
                    HttpStatus = null,
                    Success = false,
                    ErrorMessage = preflightError.UserMessage,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });

                job.Status = FiscalJobStatus.Failed.ToString();
                job.ErrorMessage = preflightError.UserMessage;
                job.Attempts += 1;
                job.NextAttemptAt = null;
                job.LockedAt = null;
                job.LockedBy = null;
                job.UpdatedAt = DateTimeOffset.UtcNow;

                await db.SaveChangesAsync(stoppingToken);
                _logger.LogWarning("[FiscalJobWorker] preflight rejected job {JobId} doc {DocId} code={Code}", job.Id, doc.Id, preflightError.Code);
                return;
            }

            // Consume NFC-e number/series safely under lock (idempotent).
            await numbering.EnsureNfceNumberAsync(doc.Id, stoppingToken);

            var (provider, _, _) = await resolver.ResolveAsync(doc.TenantId, doc.BranchId, stoppingToken);
            var result = await provider.IssueNfceAsync(doc.Id, stoppingToken);
            if (!result.Ok)
            {
                doc.SefazStatusCode = result.SefazStatusCode;
                doc.SefazMessage = result.SefazMessage ?? result.Message;
                doc.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(stoppingToken);
                throw new InvalidOperationException(result.Message);
            }

            doc.Status = FiscalDocumentStatus.Authorized.ToString();
            doc.AccessKey = result.AccessKey;
            doc.Protocol = result.Protocol;
            doc.SefazStatusCode = result.SefazStatusCode;
            doc.SefazMessage = result.SefazMessage;
            doc.AuthorizedAt = DateTimeOffset.UtcNow;
            doc.IssuedAt ??= doc.AuthorizedAt;
            doc.UpdatedAt = DateTimeOffset.UtcNow;

            if (!string.IsNullOrWhiteSpace(result.XmlAuthorized))
            {
                var xmlBytes = Encoding.UTF8.GetBytes(result.XmlAuthorized);
                db.FiscalFiles.Add(new Domain.Entities.FiscalFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    FileType = "xml_authorized",
                    StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/authorized.xml",
                    ContentBase64 = Convert.ToBase64String(xmlBytes),
                    HashSha256 = ComputeSha256(result.XmlAuthorized),
                    SizeBytes = xmlBytes.Length,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });
            }

            if (result.DanfePdf is { Length: > 0 })
            {
                db.FiscalFiles.Add(new Domain.Entities.FiscalFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = doc.TenantId,
                    BranchId = doc.BranchId,
                    FiscalDocumentId = doc.Id,
                    FileType = "danfe_pdf",
                    StorageKey = $"fiscal/{doc.TenantId}/{doc.BranchId}/{doc.Id}/danfe.pdf",
                    ContentBase64 = Convert.ToBase64String(result.DanfePdf),
                    HashSha256 = ComputeSha256(result.DanfePdf),
                    SizeBytes = result.DanfePdf.Length,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                });
            }

            await db.SaveChangesAsync(stoppingToken);

            // Guarantee files (local-first, fallback Focus) in case Focus publishes URLs after initial authorization.
            await fileEnsurer.EnsureAuthorizedFilesAsync(doc.Id, stoppingToken);

            job.Status = "success";
            job.ErrorMessage = null;
            job.Attempts += 1;
            job.NextAttemptAt = null;
            job.LockedAt = null;
            job.LockedBy = null;
            job.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(stoppingToken);

            _logger.LogInformation("[FiscalJobWorker] success job {JobId} doc {DocId}", job.Id, doc.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[FiscalJobWorker] failed job {JobId}", job.Id);

            // retry backoff
            job.Attempts += 1;
            job.ErrorMessage = ex.Message;
            job.Status = job.Attempts >= job.MaxAttempts ? FiscalJobStatus.Failed.ToString() : FiscalJobStatus.Retrying.ToString();
            job.NextAttemptAt = job.Status == FiscalJobStatus.Retrying.ToString() ? DateTimeOffset.UtcNow.AddSeconds(Math.Min(60, 2 * job.Attempts)) : null;
            job.LockedAt = null;
            job.LockedBy = null;
            job.UpdatedAt = DateTimeOffset.UtcNow;

            var doc = await db.FiscalDocuments
                .FirstOrDefaultAsync(x => x.Id == job.FiscalDocumentId && x.TenantId == job.TenantId && x.DeletedAt == null, stoppingToken);
            if (doc is not null)
            {
                doc.Status = FiscalDocumentStatus.Failed.ToString();
                doc.SefazMessage = ex.Message;
                doc.UpdatedAt = DateTimeOffset.UtcNow;
            }

            await db.SaveChangesAsync(stoppingToken);
        }
    }

    private static async Task SetDocStatusAsync(AppDbContext db, Domain.Entities.FiscalDocument doc, string status, CancellationToken ct)
    {
        doc.Status = status;
        doc.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static string ComputeSha256(string content)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        return ComputeSha256(bytes);
    }

    private static string ComputeSha256(byte[] bytes)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
