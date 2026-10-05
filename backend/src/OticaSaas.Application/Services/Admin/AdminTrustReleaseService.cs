using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public sealed class AdminTrustReleaseService
{
    private readonly AppDbContext _dbContext;
    private readonly IInternalAuditService _auditService;
    private readonly IMemoryCache _cache;

    public AdminTrustReleaseService(
        AppDbContext dbContext,
        IInternalAuditService auditService,
        IMemoryCache cache)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _cache = cache;
    }

    public async Task<PagedResult<TrustReleaseDto>> ListTrustReleasesAsync(
        int page,
        int pageSize,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var query = _dbContext.TrustReleases
            .Include(r => r.Tenant)
            .AsNoTracking();

        if (tenantId.HasValue)
        {
            query = query.Where(r => r.TenantId == tenantId.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new TrustReleaseDto
            {
                Id = r.Id,
                TenantId = r.TenantId,
                TenantName = r.Tenant != null ? r.Tenant.Name : "Desconhecido",
                Reason = r.Reason,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                Status = r.Status,
                Observations = r.Observations,
                MaximumDaysAllowed = r.MaximumDaysAllowed,
                IsExpiredAutomatically = r.IsExpiredAutomatically,
                ExpirationReason = r.ExpirationReason,
                ExpiredAt = r.ExpiredAt,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<TrustReleaseDto>
        {
            Items = items,
            TotalItems = totalItems,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task GrantTrustReleaseAsync(
        Guid tenantId,
        int days,
        string reason,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant == null) throw new KeyNotFoundException("Tenant não encontrado.");

        // Check if there is already an active trust release
        var hasActive = await _dbContext.TrustReleases
            .AnyAsync(r => r.TenantId == tenantId && r.Status == "active", cancellationToken);

        if (hasActive)
        {
            throw new InvalidOperationException("Este tenant já possui uma liberação em Modo Confiança ativa.");
        }

        var now = DateTimeOffset.UtcNow;
        var trustRelease = new TrustRelease
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Reason = reason,
            StartDate = now,
            EndDate = now.AddDays(days),
            RequestedByUserId = adminUserId,
            ApprovedByUserId = adminUserId,
            PreviousBillingStatus = tenant.SubscriptionStatus,
            PreviousAccessStatus = tenant.Status,
            MaximumDaysAllowed = days,
            Status = "active",
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.TrustReleases.Add(trustRelease);

        // Update Tenant State
        tenant.SubscriptionStatus = "TrustRelease";
        tenant.Status = "active";
        tenant.AccessRestrictionMode = "FullAccess";
        tenant.UpdatedAt = now;

        // Invalidate access cache
        _cache.Remove($"tenant-access-{tenantId}");

        // Audit Logs
        await _auditService.LogAsync(
            adminUserId: adminUserId,
            action: "trust_release.granted",
            targetEntity: "Tenant",
            targetId: tenantId.ToString(),
            description: $"Liberação em Modo Confiança concedida por {days} dias. Motivo: {reason}",
            ipAddress: "0.0.0.0",
            userAgent: "System",
            oldValues: new { Status = trustRelease.PreviousAccessStatus, SubStatus = trustRelease.PreviousBillingStatus },
            newValues: new { Status = "active", SubStatus = "TrustRelease" },
            cancellationToken: cancellationToken
        );

        _dbContext.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OccurredAt = now,
            ActorUserId = adminUserId,
            Action = "TRUST_RELEASE_GRANTED",
            EntityType = "Tenant",
            EntityId = tenantId,
            Source = "TrustReleaseService",
            After = System.Text.Json.JsonSerializer.Serialize("TrustRelease")
        });

        // Add transaction entry to ledger
        var latestLedger = await _dbContext.TenantFinancialLedgers
            .Where(l => l.TenantId == tenantId)
            .OrderByDescending(l => l.PerformedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var prevBalance = latestLedger?.NewBalance ?? 0;
        _dbContext.TenantFinancialLedgers.Add(new TenantFinancialLedger
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TransactionType = "TrustReleaseGranted",
            ReferenceType = "TrustRelease",
            ReferenceId = trustRelease.Id,
            PreviousBalance = prevBalance,
            Amount = 0,
            NewBalance = prevBalance,
            PerformedBy = adminUserId,
            PerformedAt = now,
            Description = $"Modo Confiança ativado por {days} dias. Motivo: {reason}"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeTrustReleaseAsync(
        Guid trustReleaseId,
        string reason,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        var release = await _dbContext.TrustReleases
            .Include(r => r.Tenant)
            .FirstOrDefaultAsync(r => r.Id == trustReleaseId, cancellationToken);

        if (release == null) throw new KeyNotFoundException("Liberação não encontrada.");
        if (release.Status != "active") throw new InvalidOperationException("Esta liberação já não está ativa.");

        var now = DateTimeOffset.UtcNow;
        release.Status = "revoked";
        release.Observations = $"Revogado manualmente. Motivo: {reason}";
        release.UpdatedAt = now;

        if (release.Tenant != null)
        {
            // Restore previous status
            release.Tenant.Status = release.PreviousAccessStatus;
            release.Tenant.SubscriptionStatus = release.PreviousBillingStatus;
            
            if (release.Tenant.Status == "blocked" || release.Tenant.Status == "suspended")
            {
                release.Tenant.AccessRestrictionMode = "Blocked";
            }
            
            release.Tenant.UpdatedAt = now;

            // Invalidate Cache
            _cache.Remove($"tenant-access-{release.TenantId}");

            // Domain events
            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = release.TenantId,
                OccurredAt = now,
                ActorUserId = adminUserId,
                Action = "TRUST_RELEASE_REVOKED",
                EntityType = "Tenant",
                EntityId = release.TenantId,
                Source = "TrustReleaseService",
                After = System.Text.Json.JsonSerializer.Serialize(release.Tenant.Status)
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class TrustReleaseDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset EndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Observations { get; set; }
    public int MaximumDaysAllowed { get; set; }
    public bool IsExpiredAutomatically { get; set; }
    public string? ExpirationReason { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
