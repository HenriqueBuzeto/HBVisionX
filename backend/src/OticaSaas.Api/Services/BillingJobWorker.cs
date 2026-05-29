using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Constants;
using OticaSaas.Api.Enums;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Npgsql;

namespace OticaSaas.Api.Services;

public sealed class BillingJobWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BillingJobWorker> _logger;

    public BillingJobWorker(IServiceScopeFactory scopeFactory, ILogger<BillingJobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Runs periodically inside the API process.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[billing] erro ao executar jobs");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch
            {
                // ignore
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Concurrency protection for multi-instance deployments.
        // Uses pg_try_advisory_lock to ensure only one worker executes at a time.
        var lockAcquired = await TryAcquireAdvisoryLockAsync(db, cancellationToken);
        if (!lockAcquired)
        {
            _logger.LogInformation("[billing] job skip (advisory lock não adquirido)");
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        try
        {
            await EnsureMonthlyInvoicesAsync(db, now, today, cancellationToken);
            await UpdateOverduesAndSubscriptionStatusesAsync(db, now, today, cancellationToken);
        }
        finally
        {
            await ReleaseAdvisoryLockAsync(db, cancellationToken);
        }
    }

    private static async Task<bool> TryAcquireAdvisoryLockAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        // Arbitrary, stable lock key for billing jobs.
        const long lockKey = 730_001;

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(cancellationToken);
        }

        await using var cmd = new NpgsqlCommand("SELECT pg_try_advisory_lock(@k)", conn);
        cmd.Parameters.AddWithValue("k", lockKey);
        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result is bool b && b;
    }

    private static async Task ReleaseAdvisoryLockAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        const long lockKey = 730_001;

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(cancellationToken);
        }

        await using var cmd = new NpgsqlCommand("SELECT pg_advisory_unlock(@k)", conn);
        cmd.Parameters.AddWithValue("k", lockKey);
        _ = await cmd.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task EnsureMonthlyInvoicesAsync(
        AppDbContext db,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var dueTodayOrPast = await db.Subscriptions
            .Where(x => x.DeletedAt == null)
            .Where(x => x.NextBillingAt.HasValue && x.NextBillingAt.Value <= now)
            .OrderBy(x => x.NextBillingAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        foreach (var sub in dueTodayOrPast)
        {
            var amount = sub.MonthlyAmount;

            // If you haven't configured plan/price yet, we skip generating invoices.
            if (amount <= 0m)
            {
                sub.NextBillingAt = (sub.NextBillingAt ?? now).AddMonths(1);
                sub.UpdatedAt = now;
                continue;
            }

            var issueDate = today;
            var dueDate = today;
            var competence = today.ToString("yyyy-MM");

            var invoiceExists = await db.SubscriptionInvoices
                .AsNoTracking()
                .AnyAsync(x => x.TenantId == sub.TenantId && x.SubscriptionId == sub.Id && x.DeletedAt == null && x.Competence == competence, cancellationToken);

            if (!invoiceExists)
            {
                db.SubscriptionInvoices.Add(new SubscriptionInvoice
                {
                    Id = Guid.NewGuid(),
                    TenantId = sub.TenantId,
                    SubscriptionId = sub.Id,
                    Status = "open",
                    Competence = competence,
                    IssueDate = issueDate,
                    DueDate = dueDate,
                    PaidAt = null,
                    OverdueAt = null,
                    Amount = amount,
                    Currency = sub.Currency,
                    Provider = sub.Provider,
                    ProviderInvoiceId = null,
                    ProviderPayload = null,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            sub.NextBillingAt = (sub.NextBillingAt ?? now).AddMonths(1);
            sub.CurrentPeriodStartedAt = sub.CurrentPeriodStartedAt ?? now;
            sub.CurrentPeriodEndsAt = sub.CurrentPeriodEndsAt ?? now.AddMonths(1);
            sub.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task UpdateOverduesAndSubscriptionStatusesAsync(
        AppDbContext db,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var openInvoices = await db.SubscriptionInvoices
            .Where(x => x.DeletedAt == null)
            .Where(x => x.Status == "open" && x.DueDate < today)
            .Take(500)
            .ToListAsync(cancellationToken);

        foreach (var inv in openInvoices)
        {
            inv.Status = "overdue";
            inv.OverdueAt = inv.OverdueAt ?? now;
            inv.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);

        var subs = await db.Subscriptions
            .Where(x => x.DeletedAt == null)
            .Take(500)
            .ToListAsync(cancellationToken);

        foreach (var sub in subs)
        {
            var status = (sub.Status ?? string.Empty).Trim().ToLowerInvariant();

            if (status == "canceled")
                continue;

            if (status == "trialing" && sub.TrialEndsAt.HasValue && sub.TrialEndsAt.Value <= now)
            {
                sub.Status = SubscriptionStatus.Active.ToString();
            }

            var hasOverdue = await db.SubscriptionInvoices
                .AsNoTracking()
                .AnyAsync(x => x.TenantId == sub.TenantId && x.SubscriptionId == sub.Id && x.DeletedAt == null && x.Status == "overdue", cancellationToken);

            var graceActive = sub.GraceUntil.HasValue && sub.GraceUntil.Value > now;

            if (hasOverdue)
            {
                if (!graceActive)
                {
                    if (status != "suspended")
                    {
                        sub.Status = "past_due";
                        sub.PastDueAt = sub.PastDueAt ?? now;
                    }

                    if (status == "past_due")
                    {
                        sub.Status = "suspended";
                        sub.SuspendedAt = sub.SuspendedAt ?? now;
                    }
                }
                else
                {
                    if (status != "suspended")
                    {
                        sub.Status = "past_due";
                        sub.PastDueAt = sub.PastDueAt ?? now;
                    }
                }
            }
            else
            {
                if (status is "past_due" or "suspended")
                {
                    sub.Status = SubscriptionStatus.Active.ToString();
                    sub.GraceUntil = null;
                    sub.ReactivatedAt = now;
                }
            }

            sub.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
