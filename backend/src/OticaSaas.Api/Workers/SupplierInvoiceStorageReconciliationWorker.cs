using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Workers
{
    public sealed class SupplierInvoiceStorageReconciliationWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SupplierInvoiceStorageReconciliationWorker> _logger;

        public SupplierInvoiceStorageReconciliationWorker(IServiceProvider serviceProvider, ILogger<SupplierInvoiceStorageReconciliationWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("SupplierInvoiceStorageReconciliationWorker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ReconcileStoragePendingJobsAsync(stoppingToken);
                    await CleanupTemporaryStorageAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in SupplierInvoiceStorageReconciliationWorker loop.");
                }

                // Poll every 30 seconds
                await Task.Delay(30000, stoppingToken);
            }
        }

        private async Task ReconcileStoragePendingJobsAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var storageCoordinator = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceStorageCoordinator>();

            var pendingJobs = await db.SupplierInvoiceImportJobs
                .Where(j => j.Status == "PROMOTION_PENDING")
                .ToListAsync(cancellationToken);

            foreach (var job in pendingJobs)
            {
                try
                {
                    if (job.SupplierInvoiceId.HasValue)
                    {
                        Guid systemUserId = Guid.Empty;
                        await storageCoordinator.PromoteStorageAsync(
                            job.TenantId, 
                            job.Id, 
                            job.SupplierInvoiceId.Value, 
                            systemUserId, 
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to reconcile promotion for job {JobId}.", job.Id);
                }
            }
        }

        private async Task CleanupTemporaryStorageAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var storageService = scope.ServiceProvider.GetRequiredService<INfeStorageService>();

            var jobsToCleanup = await db.SupplierInvoiceImportJobs
                .Where(j => j.Status == "COMPLETED" && j.CleanupRequired && j.TemporaryStorageKey != null)
                .ToListAsync(cancellationToken);

            foreach (var job in jobsToCleanup)
            {
                try
                {
                    if (!string.IsNullOrEmpty(job.TemporaryStorageKey))
                    {
                        await storageService.DeleteAsync(job.TenantId, job.TemporaryStorageKey, cancellationToken);
                        job.CleanupRequired = false;
                        await db.SaveChangesAsync(cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete temporary XML file for job {JobId}: {Message}", job.Id, ex.Message);
                    job.LastStorageError = $"Cleanup failed: {ex.Message}";
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
        }
    }
}
