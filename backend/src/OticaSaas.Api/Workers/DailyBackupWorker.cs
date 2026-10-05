using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Infrastructure.Security;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Domain.Common;

namespace OticaSaas.Api.Workers;

public class DailyBackupWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DailyBackupWorker> _logger;
    private readonly IConfiguration _configuration;

    public DailyBackupWorker(
        IServiceProvider serviceProvider,
        ILogger<DailyBackupWorker> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("[DailyBackupWorker] Background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var nextRun = now.Date.AddHours(2);
            if (now >= nextRun)
            {
                nextRun = nextRun.AddDays(1);
            }

            var delay = nextRun - now;
            _logger.LogInformation("[DailyBackupWorker] Next backup scheduled for {NextRun} UTC (in {DelayHours:F2} hours).", nextRun, delay.TotalHours);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            try
            {
                _logger.LogInformation("[DailyBackupWorker] Triggering scheduled backup...");
                using var scope = _serviceProvider.CreateScope();
                var backupService = scope.ServiceProvider.GetRequiredService<BackupService>();
                
                // Determine retention category based on day
                string category = "daily";
                if (DateTime.UtcNow.Day == 1)
                {
                    category = "monthly";
                }
                else if (DateTime.UtcNow.DayOfWeek == DayOfWeek.Sunday)
                {
                    category = "weekly";
                }

                var history = await backupService.RunBackupAsync(category, null, stoppingToken);

                if (history.Status == "Completed")
                {
                    await ApplyRetentionPolicyAsync(scope.ServiceProvider, category, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DailyBackupWorker] Error during scheduled backup execution.");
            }
        }
    }

    private async Task ApplyRetentionPolicyAsync(IServiceProvider sp, string category, CancellationToken cancellationToken)
    {
        _logger.LogInformation("[DailyBackupWorker] Applying backup retention policy for category: {Category}...", category);
        var dbContext = sp.GetRequiredService<AppDbContext>();

        var storageMode = Environment.GetEnvironmentVariable("BACKUP_STORAGE") ?? _configuration["Backup:Storage"] ?? "local";
        IBackupStorageProvider storageProvider = storageMode.ToLowerInvariant() == "s3"
            ? new S3StorageProvider(_configuration)
            : new LocalFileStorageProvider();

        int keepCount = category switch
        {
            "daily" => 7,
            "weekly" => 4,
            "monthly" => 12,
            _ => 999
        };

        var backups = await dbContext.BackupHistories
            .Where(b => b.RetentionCategory == category && b.Status == "Completed")
            .OrderByDescending(b => b.StartedAt)
            .ToListAsync(cancellationToken);

        if (backups.Count > keepCount)
        {
            var oldBackups = backups.Skip(keepCount).ToList();
            _logger.LogInformation("[DailyBackupWorker] Pruning {Count} obsolete backups...", oldBackups.Count);

            foreach (var old in oldBackups)
            {
                try
                {
                    _logger.LogInformation("[DailyBackupWorker] Deleting storage file: {FileName}", old.FileName);
                    await storageProvider.DeleteAsync(old.FileName, cancellationToken);
                    dbContext.BackupHistories.Remove(old);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[DailyBackupWorker] Failed to prune backup file: {FileName}", old.FileName);
                }
            }
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
