using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Workers;

public sealed class SimulatedContingencyWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SimulatedContingencyWorker> _logger;
    private static int _intervalSeconds = 300; // 5 minutes default

    public SimulatedContingencyWorker(
        IServiceProvider serviceProvider,
        ILogger<SimulatedContingencyWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public static void SetIntervalSeconds(int seconds)
    {
        _intervalSeconds = seconds;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SimulatedContingencyWorker iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingContingenciesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao reprocessar contingências simuladas no Worker.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), stoppingToken);
        }
    }

    private async Task ProcessPendingContingenciesAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var providerResolver = scope.ServiceProvider.GetRequiredService<FiscalProviderResolver>();
        var auditLog = scope.ServiceProvider.GetRequiredService<AuditLogService>();

        // Query documents using Raw SQL FOR UPDATE SKIP LOCKED
        // Selects contingency_pending documents where NextRetryAt <= now()
        var pendingDocs = await db.FiscalDocuments
            .FromSqlRaw(@"
                SELECT * FROM fiscal_documents
                WHERE status = 'contingency_pending'
                  AND next_retry_at <= NOW()
                  AND deleted_at IS NULL
                FOR UPDATE SKIP LOCKED")
            .ToListAsync(stoppingToken);

        if (pendingDocs.Count == 0) return;

        _logger.LogInformation("Encontrados {Count} documentos em contingência para transmissão.", pendingDocs.Count);

        foreach (var doc in pendingDocs)
        {
            if (stoppingToken.IsCancellationRequested) break;

            var (provider, _, _) = await providerResolver.ResolveAsync(doc.TenantId, doc.BranchId, stoppingToken);

            doc.TransmissionAttempts++;
            doc.LastTransmissionAttemptAt = DateTimeOffset.UtcNow;

            var startTime = DateTimeOffset.UtcNow;
            IssueFiscalDocumentResult result;
            try
            {
                result = await provider.IssueNfceAsync(doc.Id, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro de infraestrutura ao retransmitir documento {Id}", doc.Id);
                result = new IssueFiscalDocumentResult(
                    Ok: false,
                    Status: "failed",
                    Message: ex.Message,
                    AccessKey: null,
                    Protocol: null,
                    SefazStatusCode: "500",
                    SefazMessage: "Erro interno no worker",
                    XmlAuthorized: null,
                    DanfePdf: null);
            }
            var durationMs = (int)(DateTimeOffset.UtcNow - startTime).TotalMilliseconds;

            var statusAfter = result.Ok ? "authorized_simulated" : "contingency_pending";

            // Log attempt
            var log = new FiscalTransmissionLog
            {
                Id = Guid.NewGuid(),
                TenantId = doc.TenantId,
                BranchId = doc.BranchId,
                FiscalDocumentId = doc.Id,
                AttemptNumber = doc.TransmissionAttempts,
                StatusBefore = "contingency_pending",
                StatusAfter = statusAfter,
                RequestPayload = $"Worker retry attempt {doc.TransmissionAttempts}",
                ResponsePayload = result.Message,
                ErrorMessage = result.Ok ? null : result.Message,
                DurationMs = durationMs,
                ProviderName = "MockFiscalProvider"
            };
            db.FiscalTransmissionLogs.Add(log);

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
                doc.LastError = null;

                // Sync status to parent Sale if linked
                if (doc.SaleId.HasValue)
                {
                    var sale = await db.Sales.FirstOrDefaultAsync(s => s.Id == doc.SaleId.Value, stoppingToken);
                    if (sale is not null)
                    {
                        sale.FiscalStatus = "authorized_simulated";
                    }
                }

                await auditLog.LogAsync(
                    doc.TenantId, "fiscal.authorized_contingency", "FiscalDocument", doc.Id, Guid.Empty, doc.BranchId,
                    before: new { Status = "contingency_pending" }, after: new { doc.Id, doc.AccessKey, doc.Protocol, doc.Status },
                    cancellationToken: stoppingToken);
            }
            else
            {
                doc.LastError = result.Message;

                if (doc.TransmissionAttempts >= doc.MaxRetries)
                {
                    // Mark as rejected/failed completely
                    doc.Status = "rejected_simulated";
                    
                    if (doc.SaleId.HasValue)
                    {
                        var sale = await db.Sales.FirstOrDefaultAsync(s => s.Id == doc.SaleId.Value, stoppingToken);
                        if (sale is not null)
                        {
                            sale.FiscalStatus = "rejected_simulated";
                        }
                    }

                    await auditLog.LogAsync(
                        doc.TenantId, "fiscal.contingency_failed_permanently", "FiscalDocument", doc.Id, Guid.Empty, doc.BranchId,
                        before: new { Status = "contingency_pending" }, after: new { doc.Id, doc.Status, Reason = result.Message },
                        cancellationToken: stoppingToken);
                }
                else
                {
                    // Exponential backoff retry delay calculation (5 min, 10 min, 20 min, etc.)
                    var backoffMinutes = 5 * Math.Pow(2, doc.TransmissionAttempts - 1);
                    doc.NextRetryAt = DateTimeOffset.UtcNow.AddMinutes(backoffMinutes);

                    await auditLog.LogAsync(
                        doc.TenantId, "fiscal.contingency_retry_scheduled", "FiscalDocument", doc.Id, Guid.Empty, doc.BranchId,
                        before: new { Status = "contingency_pending" }, after: new { doc.Id, doc.TransmissionAttempts, doc.NextRetryAt },
                        cancellationToken: stoppingToken);
                }
            }

            await db.SaveChangesAsync(stoppingToken);
        }
    }
}
