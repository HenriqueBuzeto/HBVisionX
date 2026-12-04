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
        // Regra de Negócio HB Vision X: Duração máxima de 72 horas (3 dias)
        if (days < 1 || days > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "A liberação em Modo Confiança é permitida por no máximo 72 horas (3 dias).");
        }

        // Execução sob transação explícita com Lock Pessimista (SELECT ... FOR UPDATE) quando em banco relacional
        var isRelational = _dbContext.Database.IsRelational();
        
        async Task ExecuteGrantCoreAsync()
        {
            // 1. Adquire bloqueio exclusivo na linha do tenant no PostgreSQL
            // e garante que a entidade seja recarregada do banco se já estiver sendo rastreada
            Tenant? tenant;
            if (isRelational)
            {
                tenant = await _dbContext.Tenants
                    .FromSqlRaw("SELECT * FROM tenants WHERE id = {0} FOR UPDATE", tenantId)
                    .AsTracking()
                    .FirstOrDefaultAsync(cancellationToken);
            }
            else
            {
                tenant = await _dbContext.Tenants
                    .AsTracking()
                    .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
            }

            if (tenant == null)
            {
                throw new KeyNotFoundException("Tenant não encontrado.");
            }

            if (isRelational)
            {
                // Forçar recarregamento caso já estivesse no ChangeTracker antes do lock
                await _dbContext.Entry(tenant).ReloadAsync(cancellationToken);
            }

                // 2. Proteção contra Suspensão Administrativa / Segurança / Cancelamento Definitivo
                // Modo Confiança é instrumento EXCLUSIVO para contingência/carência financeira
                var status = tenant.Status?.ToLowerInvariant();
                var subStatus = tenant.SubscriptionStatus?.ToLowerInvariant();
                var restriction = tenant.AccessRestrictionMode?.ToLowerInvariant();

                if (status == "suspended" || subStatus == "suspended")
                {
                    throw new InvalidOperationException("Operação não permitida: o tenant está sob suspensão administrativa ou bloqueio de segurança.");
                }

                if (status == "canceled" || subStatus == "canceled" || status == "terminated")
                {
                    throw new InvalidOperationException("Operação não permitida: o contrato deste tenant está rescindido ou cancelado definitivamente.");
                }

                // 3. Serialização: Verificar se já existe liberação ativa
                var hasActive = await _dbContext.TrustReleases
                    .AnyAsync(r => r.TenantId == tenantId && r.Status == "active", cancellationToken);

                if (hasActive)
                {
                    throw new InvalidOperationException("Este tenant já possui uma liberação em Modo Confiança ativa.");
                }

                var now = DateTimeOffset.UtcNow;
                var thirtyDaysAgo = now.AddDays(-30);

                // 4. Regra de Negócio Canônica HB Vision X: Janela móvel de 30 dias
                // Qualquer concessão anterior (ativa, expirada ou revogada) criada nos últimos 30 dias impede nova concessão
                var alreadyGrantedInRollingWindow = await _dbContext.TrustReleases
                    .AnyAsync(r => r.TenantId == tenantId && r.CreatedAt >= thirtyDaysAgo, cancellationToken);

                if (alreadyGrantedInRollingWindow)
                {
                    throw new InvalidOperationException("Limite de política atingido: o tenant já recebeu uma liberação em Modo Confiança nos últimos 30 dias (janela móvel).");
                }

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

                // Atualizar estado do Tenant sob lock
                tenant.SubscriptionStatus = "TrustRelease";
                tenant.Status = "active";
                tenant.AccessRestrictionMode = "FullAccess";
                tenant.UpdatedAt = now;

                // Auditoria Administrativa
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

                // Lançamento de rastreabilidade no Ledger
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
                _cache.Remove($"tenant-access-{tenantId}");
        }

        if (isRelational)
        {
            var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
            await executionStrategy.ExecuteAsync(async () =>
            {
                await using var tx = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
                try
                {
                    await ExecuteGrantCoreAsync();
                    await tx.CommitAsync(cancellationToken);
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken);
                    throw;
                }
            });
        }
        else
        {
            await ExecuteGrantCoreAsync();
        }
    }

    public async Task RevokeTrustReleaseAsync(
        Guid trustReleaseId,
        string reason,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        var isRelational = _dbContext.Database.IsRelational();

        async Task ExecuteRevokeCoreAsync()
        {
            var release = await _dbContext.TrustReleases
                .Include(r => r.Tenant)
                .FirstOrDefaultAsync(r => r.Id == trustReleaseId, cancellationToken);

            if (release == null) throw new KeyNotFoundException("Liberação não encontrada.");
            if (release.Status != "active") throw new InvalidOperationException("Esta liberação já não está ativa.");

            Tenant? tenant;
            if (isRelational)
            {
                tenant = await _dbContext.Tenants
                    .FromSqlRaw("SELECT * FROM tenants WHERE id = {0} FOR UPDATE", release.TenantId)
                    .AsTracking()
                    .FirstOrDefaultAsync(cancellationToken);

                if (tenant != null)
                {
                    await _dbContext.Entry(tenant).ReloadAsync(cancellationToken);
                }
            }
            else
            {
                tenant = await _dbContext.Tenants
                    .AsTracking()
                    .FirstOrDefaultAsync(t => t.Id == release.TenantId, cancellationToken);
            }

            var now = DateTimeOffset.UtcNow;
            release.Status = "revoked";
            release.Observations = $"Revogado manualmente. Motivo: {reason}";
            release.UpdatedAt = now;

            if (tenant != null)
            {
                // Restaura status anterior preservando integridade se ainda estava sob liberação
                var isStillDelinquent = tenant.SubscriptionStatus == "TrustRelease";
                if (isStillDelinquent)
                {
                    tenant.Status = release.PreviousAccessStatus;
                    tenant.SubscriptionStatus = release.PreviousBillingStatus;

                    if (tenant.Status == "blocked" || tenant.Status == "suspended")
                    {
                        tenant.AccessRestrictionMode = "Blocked";
                    }
                }

                tenant.UpdatedAt = now;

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
                    After = System.Text.Json.JsonSerializer.Serialize(tenant.Status)
                });
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            _cache.Remove($"tenant-access-{release.TenantId}");
        }

        if (isRelational)
        {
            var executionStrategy = _dbContext.Database.CreateExecutionStrategy();
            await executionStrategy.ExecuteAsync(async () =>
            {
                await using var tx = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
                try
                {
                    await ExecuteRevokeCoreAsync();
                    await tx.CommitAsync(cancellationToken);
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken);
                    throw;
                }
            });
        }
        else
        {
            await ExecuteRevokeCoreAsync();
        }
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
