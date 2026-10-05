using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Workers
{
    public sealed class SupplierInvoiceImportWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SupplierInvoiceImportWorker> _logger;
        private readonly string _workerId;

        public SupplierInvoiceImportWorker(IServiceProvider serviceProvider, ILogger<SupplierInvoiceImportWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _workerId = $"worker-{Guid.NewGuid()}";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("SupplierInvoiceImportWorker started (ID: {WorkerId}).", _workerId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessNextJobAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in SupplierInvoiceImportWorker loop.");
                }

                // Poll every 5 seconds
                await Task.Delay(5000, stoppingToken);
            }
        }

        private async Task ProcessNextJobAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var processor = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceImportProcessor>();

            SupplierInvoiceImportJob? job = null;
            var isInMemory = db.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";

            using var transaction = isInMemory ? null : await db.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                if (isInMemory)
                {
                    // InMemory fallback (not thread-safe, but sufficient for in-memory unit tests)
                    job = await db.SupplierInvoiceImportJobs
                        .Where(j => j.Status == "QUEUED" || (j.Status == "PROCESSING" && j.LeaseExpiresAt < DateTimeOffset.UtcNow))
                        .OrderBy(j => j.StartedAt)
                        .FirstOrDefaultAsync(cancellationToken);
                }
                else
                {
                    // Atomic acquire using PostgreSQL SKIP LOCKED
                    job = await db.SupplierInvoiceImportJobs
                        .FromSqlRaw(@"
                            SELECT * FROM supplier_invoice_import_jobs
                            WHERE status = 'QUEUED'
                               OR (status = 'PROCESSING' AND lease_expires_at < NOW())
                            ORDER BY started_at
                            FOR UPDATE SKIP LOCKED
                            LIMIT 1")
                        .FirstOrDefaultAsync(cancellationToken);
                }

                if (job == null)
                {
                    return;
                }

                // 2. Lock the job (atomic lease activation)
                job.Status = "PROCESSING";
                job.LockedBy = _workerId;
                job.LockedAt = DateTimeOffset.UtcNow;
                job.LeaseExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
                job.LastHeartbeatAt = DateTimeOffset.UtcNow;
                job.AttemptCount++;

                await db.SaveChangesAsync(cancellationToken);
                if (transaction != null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to lock the next import job.");
                if (transaction != null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }
                return;
            }

            // 3. Process the job outside the acquisition lock transaction
            CancellationTokenSource? heartbeatCts = null;
            Task? heartbeatTask = null;

            try
            {
                // Start a background heartbeat loop to renew the lease
                heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                heartbeatTask = StartHeartbeatLoopAsync(job.TenantId, job.Id, heartbeatCts.Token);

                // Run processor
                Guid systemUserId = Guid.Empty; // System/Worker UserId representation
                await processor.ProcessJobAsync(job.TenantId, job.Id, systemUserId, cancellationToken);

                // Stop heartbeat
                heartbeatCts.Cancel();
                await heartbeatTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing import job {JobId}.", job.Id);

                // Stop heartbeat
                if (heartbeatCts != null)
                {
                    heartbeatCts.Cancel();
                    try { await heartbeatTask!; } catch { /* Ignore task cancellation exceptions */ }
                }

                // Handle retries and failures
                using var failScope = _serviceProvider.CreateScope();
                var failDb = failScope.ServiceProvider.GetRequiredService<AppDbContext>();

                var failJob = await failDb.SupplierInvoiceImportJobs
                    .FirstOrDefaultAsync(j => j.Id == job.Id, cancellationToken);

                if (failJob != null)
                {
                    // Check if it failed definitely (already marked as FAILED by processor)
                    if (failJob.Status != "FAILED" && failJob.Status != "COMPLETED")
                    {
                        if (failJob.AttemptCount >= failJob.MaxAttempts)
                        {
                            failJob.Status = "FAILED";
                            failJob.FailedAt = DateTimeOffset.UtcNow;
                            failJob.FailureCode = "MAX_ATTEMPTS_EXCEEDED";
                            failJob.FailureMessage = $"Job failed after exceeding max attempts ({failJob.MaxAttempts}). Last error: {ex.Message}";
                        }
                        else
                        {
                            // Schedule retry
                            failJob.Status = "QUEUED";
                            failJob.NextRetryAt = DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, failJob.AttemptCount) * 5); // backoff
                            failJob.LockedBy = null;
                            failJob.LockedAt = null;
                            failJob.LeaseExpiresAt = null;
                            failJob.LastStorageError = ex.Message;
                        }
                        await failDb.SaveChangesAsync(cancellationToken);
                    }
                }
            }
            finally
            {
                heartbeatCts?.Dispose();
            }
        }

        private async Task StartHeartbeatLoopAsync(Guid tenantId, Guid jobId, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // Delay for 1 minute before next heartbeat
                    await Task.Delay(TimeSpan.FromMinutes(1), token);

                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var job = await db.SupplierInvoiceImportJobs
                        .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == jobId, token);

                    if (job != null && job.Status == "PROCESSING")
                    {
                        job.LastHeartbeatAt = DateTimeOffset.UtcNow;
                        job.LeaseExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5); // extend lease
                        await db.SaveChangesAsync(token);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Heartbeat failed to renew lease for job {JobId}.", jobId);
                }
            }
        }
    }
}
