using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text.Json;
namespace OticaSaas.Api.Workers;

public sealed class BillingLifecycleWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BillingLifecycleWorker> _logger;
    private readonly IMemoryCache _cache;

    public BillingLifecycleWorker(
        IServiceProvider serviceProvider,
        ILogger<BillingLifecycleWorker> logger,
        IMemoryCache cache)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _cache = cache;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("[BillingLifecycleWorker] Background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var now = DateTimeOffset.UtcNow;
                    var today = DateOnly.FromDateTime(now.DateTime);

                    // 1. Process Expired Trust Releases (Modo Confiança)
                    await ProcessExpiredTrustReleasesAsync(dbContext, now, stoppingToken);

                    // 2. Process Overdue Invoices and Grace Periods
                    await ProcessOverdueInvoicesAsync(dbContext, today, now, stoppingToken);

                    // 3. Process Outbox Messages (Simulate Event Bus Dispatch)
                    await ProcessOutboxMessagesAsync(dbContext, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[BillingLifecycleWorker] Error processing billing lifecycle job.");
            }

            // Runs every 30 seconds for quick reactive test and updates
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ProcessExpiredTrustReleasesAsync(AppDbContext dbContext, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var expiredReleases = await dbContext.TrustReleases
            .Include(r => r.Tenant)
            .Where(r => r.Status == "active" && r.EndDate < now)
            .ToListAsync(cancellationToken);

        foreach (var release in expiredReleases)
        {
            _logger.LogWarning($"[BillingLifecycleWorker] Trust Release expired for Tenant: {release.TenantId}");

            release.Status = "expired";
            release.IsExpiredAutomatically = true;
            release.ExpirationReason = "Tempo de liberação temporária expirado.";
            release.ExpiredAt = now;
            release.UpdatedAt = now;

            if (release.Tenant != null)
            {
                // Restore previous access restriction and billing status
                release.Tenant.Status = release.PreviousAccessStatus;
                release.Tenant.SubscriptionStatus = release.PreviousBillingStatus;

                if (release.Tenant.Status == "blocked" || release.Tenant.Status == "suspended")
                {
                    release.Tenant.AccessRestrictionMode = "Blocked";
                }

                release.Tenant.UpdatedAt = now;

                // Eject Cache
                _cache.Remove($"tenant-access-{release.TenantId}");

                // Domain Event Log
                dbContext.AuditEvents.Add(new AuditEvent
                {
                    Id = Guid.NewGuid(),
                    TenantId = release.TenantId,
                    OccurredAt = now,
                    Action = "TRUST_RELEASE_EXPIRED",
                    EntityType = "Tenant",
                    EntityId = release.TenantId,
                    Source = "BillingLifecycleWorker",
                    After = System.Text.Json.JsonSerializer.Serialize(release.Tenant.Status)
                });

                // Write Ledger entry
                var latestLedger = await dbContext.TenantFinancialLedgers
                    .Where(l => l.TenantId == release.TenantId)
                    .OrderByDescending(l => l.PerformedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                var prevBalance = latestLedger?.NewBalance ?? 0;
                dbContext.TenantFinancialLedgers.Add(new TenantFinancialLedger
                {
                    Id = Guid.NewGuid(),
                    TenantId = release.TenantId,
                    TransactionType = "TrustReleaseExpired",
                    ReferenceType = "TrustRelease",
                    ReferenceId = release.Id,
                    PreviousBalance = prevBalance,
                    Amount = 0,
                    NewBalance = prevBalance,
                    PerformedBy = Guid.Empty, // System
                    PerformedAt = now,
                    Description = "Modo Confiança expirado automaticamente."
                });

                // Add outbox message for Event Bus
                dbContext.OutboxMessages.Add(new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    EventType = "TenantBlockedEvent",
                    Payload = JsonSerializer.Serialize(new { TenantId = release.TenantId, Reason = "TrustRelease expired" }),
                    Status = "pending",
                    CreatedAt = now
                });
            }
        }

        if (expiredReleases.Any())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task ProcessOverdueInvoicesAsync(AppDbContext dbContext, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Query tenants with open invoices that are past due date
        var openInvoices = await dbContext.SubscriptionInvoices
            .Include(i => i.Tenant)
            .Where(i => i.Status == "open" && i.DueDate < today)
            .ToListAsync(cancellationToken);

        bool changesMade = false;

        foreach (var invoice in openInvoices)
        {
            if (invoice.Tenant == null) continue;

            // Skip if tenant already has trust release
            if (invoice.Tenant.SubscriptionStatus == "TrustRelease") continue;

            var gracePeriodEnd = invoice.DueDate.AddDays(invoice.Tenant.GracePeriodDays);

            if (today <= gracePeriodEnd)
            {
                // Under Grace Period
                if (invoice.Tenant.SubscriptionStatus != "GracePeriod")
                {
                    _logger.LogInformation($"[BillingLifecycleWorker] Tenant {invoice.TenantId} entered Grace Period.");
                    invoice.Tenant.SubscriptionStatus = "GracePeriod";
                    invoice.Tenant.AccessRestrictionMode = "ReadOnly"; // Partial freeze mode
                    invoice.Tenant.UpdatedAt = now;
                    _cache.Remove($"tenant-access-{invoice.TenantId}");

                    dbContext.OutboxMessages.Add(new OutboxMessage
                    {
                        Id = Guid.NewGuid(),
                        EventType = "InvoiceOverdueEvent",
                        Payload = JsonSerializer.Serialize(new { TenantId = invoice.TenantId, InvoiceId = invoice.Id }),
                        Status = "pending",
                        CreatedAt = now
                    });

                    changesMade = true;
                }
            }
            else
            {
                // Expired Grace Period -> Auto Block!
                if (invoice.Tenant.Status != "blocked")
                {
                    _logger.LogWarning($"[BillingLifecycleWorker] Grace Period expired. Blocking Tenant: {invoice.TenantId}");
                    invoice.Tenant.Status = "blocked";
                    invoice.Tenant.SubscriptionStatus = "Overdue";
                    invoice.Tenant.AccessRestrictionMode = "Blocked";
                    invoice.Tenant.UpdatedAt = now;
                    _cache.Remove($"tenant-access-{invoice.TenantId}");

                    dbContext.OutboxMessages.Add(new OutboxMessage
                    {
                        Id = Guid.NewGuid(),
                        EventType = "TenantBlockedEvent",
                        Payload = JsonSerializer.Serialize(new { TenantId = invoice.TenantId, Reason = "Overdue invoice block" }),
                        Status = "pending",
                        CreatedAt = now
                    });

                    dbContext.AuditEvents.Add(new AuditEvent
                    {
                        Id = Guid.NewGuid(),
                        TenantId = invoice.TenantId,
                        OccurredAt = now,
                        Action = "TENANT_AUTO_BLOCKED_FINANCIAL",
                        EntityType = "Tenant",
                        EntityId = invoice.TenantId,
                        Source = "BillingLifecycleWorker",
                        After = System.Text.Json.JsonSerializer.Serialize("blocked")
                    });

                    changesMade = true;
                }
            }
        }

        if (changesMade)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task ProcessOutboxMessagesAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var pendingMessages = await dbContext.OutboxMessages
            .Where(m => m.Status == "pending")
            .OrderBy(m => m.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        foreach (var msg in pendingMessages)
        {
            _logger.LogInformation($"[BillingLifecycleWorker] Event Bus Dispatched: {msg.EventType} -> Status=processed");
            msg.Status = "processed";
            msg.ProcessedAt = DateTimeOffset.UtcNow;
        }

        if (pendingMessages.Any())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
