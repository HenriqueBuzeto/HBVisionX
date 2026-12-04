using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public sealed class AdminTenantService
{
    private readonly AppDbContext _dbContext;
    private readonly IInternalAuditService _auditService;
    private readonly IMemoryCache _cache;

    public AdminTenantService(
        AppDbContext dbContext,
        IInternalAuditService auditService,
        IMemoryCache cache)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _cache = cache;
    }

    public async Task<PagedResult<AdminTenantDto>> ListTenantsAsync(
        int page,
        int pageSize,
        string? search,
        string? status,
        CancellationToken cancellationToken)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var query = _dbContext.Tenants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(t => 
                (t.Name != null && t.Name.ToLower().Contains(searchLower)) ||
                (t.CnpjRoot != null && t.CnpjRoot.Contains(search)) ||
                (t.BillingEmail != null && t.BillingEmail.ToLower().Contains(searchLower))
            );
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(t => t.Status == status);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new AdminTenantDto
            {
                Id = t.Id,
                Name = t.Name,
                Status = t.Status,
                SubscriptionStatus = t.SubscriptionStatus,
                CnpjRoot = t.CnpjRoot,
                Cnpj = t.Branches.Select(b => b.Cnpj).FirstOrDefault() ?? t.CnpjRoot,
                BillingEmail = t.BillingEmail,
                DomainSlug = t.DomainSlug,
                PlanCode = t.PlanCode,
                CreatedAt = t.CreatedAt,
                NextBillingAt = t.NextBillingAt,
                TrialEndsAt = t.TrialEndsAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminTenantDto>
        {
            Items = items,
            TotalItems = totalItems,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<AdminTenantDetailsDto?> GetTenantDetailsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null) return null;

        var branchesCount = await _dbContext.Branches
            .AsNoTracking()
            .CountAsync(b => b.TenantId == tenantId, cancellationToken);

        var activeSubscription = await _dbContext.TenantSubscriptions
            .AsNoTracking()
            .Include(s => s.SubscriptionPlan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        var recentAuditLogs = await _dbContext.AuditEvents
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        return new AdminTenantDetailsDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Status = tenant.Status,
            SubscriptionStatus = tenant.SubscriptionStatus,
            PilotTenantStatus = tenant.PilotTenantStatus,
            CnpjRoot = tenant.CnpjRoot,
            BillingEmail = tenant.BillingEmail,
            DomainSlug = tenant.DomainSlug,
            PlanCode = tenant.PlanCode,
            CreatedAt = tenant.CreatedAt,
            UpdatedAt = tenant.UpdatedAt,
            TrialStartedAt = tenant.TrialStartedAt,
            TrialEndsAt = tenant.TrialEndsAt,
            NextBillingAt = tenant.NextBillingAt,
            BranchesCount = branchesCount,
            SubscriptionPlanName = activeSubscription?.SubscriptionPlan?.Name,
            SubscriptionPlanId = activeSubscription?.SubscriptionPlanId,
            ActiveSubscriptionStatus = activeSubscription?.Status,
            PeriodEnd = activeSubscription?.PeriodEnd,
            RecentAuditLogs = recentAuditLogs
        };
    }

    public async Task UpdateTenantStatusAsync(
        Guid tenantId,
        string newStatus,
        string reason,
        Guid adminUserId,
        string ipAddress,
        string userAgent,
        CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            throw new KeyNotFoundException("Tenant não encontrado.");
        }

        var oldStatus = tenant.Status;
        var oldSubStatus = tenant.SubscriptionStatus;

        // 1. Update Tenant access status and subscription status
        tenant.Status = newStatus;
        tenant.UpdatedAt = DateTimeOffset.UtcNow;

        tenant.SubscriptionStatus = newStatus switch
        {
            "active" => "active",
            "blocked" => "suspended",
            "suspended" => "suspended",
            "trialing" => "trialing",
            "overdue" => "past_due",
            _ => tenant.SubscriptionStatus
        };

        // 2. Update active TenantSubscription if it exists
        var activeSub = await _dbContext.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);
        if (activeSub != null)
        {
            activeSub.Status = newStatus switch
            {
                "active" => "active",
                "blocked" => "blocked",
                "suspended" => "suspended",
                _ => activeSub.Status
            };
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        // 3. Eject/Invalidate memory cache for this tenant
        var cacheKey = $"tenant-access-{tenantId}";
        _cache.Remove(cacheKey);

        // 4. Save administrative audit log (InternalAdminAuditLog)
        await _auditService.LogAsync(
            adminUserId: adminUserId,
            action: "tenant.status_change",
            targetEntity: "Tenant",
            targetId: tenantId.ToString(),
            description: $"Alteração de status do tenant '{tenant.Name}'. Motivo: {reason}",
            ipAddress: ipAddress,
            userAgent: userAgent,
            oldValues: new { Status = oldStatus, SubscriptionStatus = oldSubStatus },
            newValues: new { Status = tenant.Status, SubscriptionStatus = tenant.SubscriptionStatus },
            cancellationToken: cancellationToken
        );

        // 5. Save tenant-scoped audit event (AuditEvent)
        var tenantAuditEvent = new AuditEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = adminUserId,
            Action = "TENANT_STATUS_CHANGED",
            EntityType = "Tenant",
            EntityId = tenantId,
            IpAddress = ipAddress,
            Source = "AdminSaasPanel",
            Before = JsonSerializer.Serialize(new { Status = oldStatus, SubscriptionStatus = oldSubStatus }),
            After = JsonSerializer.Serialize(new { Status = tenant.Status, SubscriptionStatus = tenant.SubscriptionStatus }),
            Metadata = JsonSerializer.Serialize(new { Reason = reason, ExecutionContext = "InternalSupport" })
        };
        _dbContext.AuditEvents.Add(tenantAuditEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AdminTenantDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string? CnpjRoot { get; set; }
    public string? Cnpj { get; set; }
    public string? BillingEmail { get; set; }
    public string? DomainSlug { get; set; }
    public string? PlanCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? NextBillingAt { get; set; }
    public DateTimeOffset? TrialEndsAt { get; set; }
}

public sealed class AdminTenantDetailsDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string PilotTenantStatus { get; set; } = string.Empty;
    public string? CnpjRoot { get; set; }
    public string? BillingEmail { get; set; }
    public string? DomainSlug { get; set; }
    public string? PlanCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? TrialStartedAt { get; set; }
    public DateTimeOffset? TrialEndsAt { get; set; }
    public DateTimeOffset? NextBillingAt { get; set; }
    
    public int BranchesCount { get; set; }
    
    // Subscription details
    public string? SubscriptionPlanName { get; set; }
    public Guid? SubscriptionPlanId { get; set; }
    public string? ActiveSubscriptionStatus { get; set; }
    public DateTimeOffset? PeriodEnd { get; set; }
    
    public List<AuditEvent> RecentAuditLogs { get; set; } = [];
}

public sealed class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalItems { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);
}
