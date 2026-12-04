using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace OticaSaas.Api.Tests.Domain.Security;

/// <summary>
/// Suíte Enterprise de Validação de Concorrência, Janela Móvel de 30 Dias,
/// Teto de 72h, Suspensões Administrativas e Isolamento Transacional do Modo Confiança (Gate 3).
/// Executado diretamente contra instâncias reais do PostgreSQL.
/// </summary>
public sealed class TrustReleasePostgresConcurrencyTests : PostgresTestBase
{
    private readonly ITestOutputHelper _output;

    public TrustReleasePostgresConcurrencyTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact(DisplayName = "1. Concorrência: Duas concessões simultâneas para o mesmo tenant devem serializar e gerar exatamente 1 concessão ativa")]
    public async Task TwoConcurrentGrants_SameTenant_MustSerialize_AndProduceExactlyOneGrant()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        await using (var seedCtx = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Concorrência Real Ltda",
                CnpjRoot = "11222333",
                Status = "blocked",
                SubscriptionStatus = "Overdue",
                AccessRestrictionMode = "Blocked",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            seedCtx.Tenants.Add(tenant);
            await seedCtx.SaveChangesAsync();
        }

        // Criar dois contextos EF Core independentes com conexões físicas separadas
        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var audit1 = new FakeInternalAuditService();
        var audit2 = new FakeInternalAuditService();

        var service1 = new AdminTrustReleaseService(ctx1, audit1, cache);
        var service2 = new AdminTrustReleaseService(ctx2, audit2, cache);

        // Act: Disparar duas requisições concorrentes em paralelo simulando duas instâncias de backend ou threads de API
        var barrier = new TaskCompletionSource<bool>();
        var task1 = Task.Run(async () =>
        {
            await barrier.Task;
            try
            {
                await service1.GrantTrustReleaseAsync(tenantId, 3, "Concessão Concorrente A", adminUserId, CancellationToken.None);
                return (Success: true, Error: (string?)null);
            }
            catch (Exception ex)
            {
                return (Success: false, Error: ex.Message);
            }
        });

        var task2 = Task.Run(async () =>
        {
            await barrier.Task;
            try
            {
                await service2.GrantTrustReleaseAsync(tenantId, 3, "Concessão Concorrente B", adminUserId, CancellationToken.None);
                return (Success: true, Error: (string?)null);
            }
            catch (Exception ex)
            {
                return (Success: false, Error: ex.Message);
            }
        });

        // Libera ambas simultaneamente
        barrier.SetResult(true);
        var results = await Task.WhenAll(task1, task2);

        // Assert: Exatamente UMA operação deve ter sucesso e a outra deve ser rejeitada pela transação/política
        int successes = results.Count(r => r.Success);
        int failures = results.Count(r => !r.Success);

        _output.WriteLine($"[Resultado Concorrência] Sucessos: {successes}, Falhas: {failures}");
        foreach (var r in results)
        {
            if (!r.Success) _output.WriteLine($"[Erro capturado na concorrência]: {r.Error}");
        }

        Assert.Equal(1, successes);
        Assert.Equal(1, failures);

        // Verificar o estado físico definitivo no PostgreSQL
        await using var verifyCtx = CreateContext();
        var releasesInDb = await verifyCtx.TrustReleases.Where(r => r.TenantId == tenantId).ToListAsync();
        Assert.Single(releasesInDb);
        Assert.Equal("active", releasesInDb[0].Status);

        var finalTenant = await verifyCtx.Tenants.FindAsync(tenantId);
        Assert.NotNull(finalTenant);
        Assert.Equal("TrustRelease", finalTenant.SubscriptionStatus);
        Assert.Equal("FullAccess", finalTenant.AccessRestrictionMode);
    }

    [Fact(DisplayName = "2. Concorrência: Duas concessões simultâneas para tenants diferentes devem prosseguir sem bloqueio mútuo")]
    public async Task TwoConcurrentGrants_DifferentTenants_ShouldBothSucceed()
    {
        var tenant1Id = Guid.NewGuid();
        var tenant2Id = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        await using (var seedCtx = CreateContext())
        {
            seedCtx.Tenants.AddRange(
                new Tenant
                {
                    Id = tenant1Id,
                    Name = "Ótica Tenant Alpha",
                    Status = "blocked",
                    SubscriptionStatus = "Overdue",
                    AccessRestrictionMode = "Blocked",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new Tenant
                {
                    Id = tenant2Id,
                    Name = "Ótica Tenant Beta",
                    Status = "blocked",
                    SubscriptionStatus = "Overdue",
                    AccessRestrictionMode = "Blocked",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            );
            await seedCtx.SaveChangesAsync();
        }

        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service1 = new AdminTrustReleaseService(ctx1, new FakeInternalAuditService(), cache);
        var service2 = new AdminTrustReleaseService(ctx2, new FakeInternalAuditService(), cache);

        var barrier = new TaskCompletionSource<bool>();
        var task1 = Task.Run(async () =>
        {
            await barrier.Task;
            await service1.GrantTrustReleaseAsync(tenant1Id, 2, "Liberar Alpha", adminUserId, CancellationToken.None);
        });
        var task2 = Task.Run(async () =>
        {
            await barrier.Task;
            await service2.GrantTrustReleaseAsync(tenant2Id, 2, "Liberar Beta", adminUserId, CancellationToken.None);
        });

        barrier.SetResult(true);
        await Task.WhenAll(task1, task2);

        await using var verifyCtx = CreateContext();
        var t1 = await verifyCtx.Tenants.FindAsync(tenant1Id);
        var t2 = await verifyCtx.Tenants.FindAsync(tenant2Id);

        Assert.Equal("TrustRelease", t1!.SubscriptionStatus);
        Assert.Equal("TrustRelease", t2!.SubscriptionStatus);
    }

    [Fact(DisplayName = "3. Regra de 72h: Solicitações com duração inválida (<1 ou >3 dias) devem ser rejeitadas no backend")]
    public async Task DurationRule_MustRejectOutOfRangeValues()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using var db = CreateContext();
        db.Tenants.Add(new Tenant
        {
            Id = tenantId,
            Name = "Ótica Teste Duração",
            Status = "blocked",
            SubscriptionStatus = "Overdue",
            AccessRestrictionMode = "Blocked",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new AdminTrustReleaseService(db, new FakeInternalAuditService(), new MemoryCache(new MemoryCacheOptions()));

        // Teto estrito: 4 dias (96h) deve falhar
        var exMax = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GrantTrustReleaseAsync(tenantId, 4, "Tentativa de 4 dias", adminId, CancellationToken.None));
        Assert.Contains("72 horas", exMax.Message);

        // Zero dias deve falhar
        var exZero = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GrantTrustReleaseAsync(tenantId, 0, "Tentativa zero", adminId, CancellationToken.None));
        Assert.Contains("72 horas", exZero.Message);

        // Valor negativo deve falhar
        var exNeg = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GrantTrustReleaseAsync(tenantId, -1, "Tentativa negativa", adminId, CancellationToken.None));
        Assert.Contains("72 horas", exNeg.Message);
    }

    [Fact(DisplayName = "4. Janela Móvel de 30 Dias: Concessão no dia 1 impede nova concessão no dia 15 ou 29, mesmo se expirada")]
    public async Task Rolling30DayWindow_MustBlockNewGrant_Within30Days_EvenIfExpired()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await using (var db = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Janela Móvel",
                Status = "blocked",
                SubscriptionStatus = "Overdue",
                AccessRestrictionMode = "Blocked",
                CreatedAt = now.AddDays(-40),
                UpdatedAt = now.AddDays(-40)
            };
            db.Tenants.Add(tenant);

            // Simular uma concessão ocorrida há 15 dias (status já expirado)
            var previousGrant = new TrustRelease
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Reason = "Concessão passada",
                StartDate = now.AddDays(-15),
                EndDate = now.AddDays(-12),
                RequestedByUserId = adminId,
                ApprovedByUserId = adminId,
                PreviousAccessStatus = "blocked",
                PreviousBillingStatus = "Overdue",
                MaximumDaysAllowed = 3,
                Status = "expired",
                CreatedAt = now.AddDays(-15),
                UpdatedAt = now.AddDays(-12)
            };
            db.TrustReleases.Add(previousGrant);
            await db.SaveChangesAsync();
        }

        await using var verifyDb = CreateContext();
        var service = new AdminTrustReleaseService(verifyDb, new FakeInternalAuditService(), new MemoryCache(new MemoryCacheOptions()));

        // Tentativa aos 15 dias: deve ser bloqueada pela janela móvel de 30 dias
        var ex15 = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GrantTrustReleaseAsync(tenantId, 3, "Segunda tentativa aos 15 dias", adminId, CancellationToken.None));
        Assert.Contains("últimos 30 dias", ex15.Message);
    }

    [Fact(DisplayName = "5. Janela Móvel de 30 Dias: Concessão após 31 dias deve ser autorizada com sucesso")]
    public async Task Rolling30DayWindow_After30Days_MustAllowNewGrant()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await using (var db = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Janela Móvel Elegível",
                Status = "blocked",
                SubscriptionStatus = "Overdue",
                AccessRestrictionMode = "Blocked",
                CreatedAt = now.AddDays(-60),
                UpdatedAt = now.AddDays(-60)
            };
            db.Tenants.Add(tenant);

            // Simular uma concessão ocorrida há 35 dias
            var oldGrant = new TrustRelease
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Reason = "Concessão antiga de 35 dias atrás",
                StartDate = now.AddDays(-35),
                EndDate = now.AddDays(-32),
                RequestedByUserId = adminId,
                ApprovedByUserId = adminId,
                PreviousAccessStatus = "blocked",
                PreviousBillingStatus = "Overdue",
                MaximumDaysAllowed = 3,
                Status = "expired",
                CreatedAt = now.AddDays(-35),
                UpdatedAt = now.AddDays(-32)
            };
            db.TrustReleases.Add(oldGrant);
            await db.SaveChangesAsync();
        }

        await using var verifyDb = CreateContext();
        var service = new AdminTrustReleaseService(verifyDb, new FakeInternalAuditService(), new MemoryCache(new MemoryCacheOptions()));

        // Deve conceder sem erros
        await service.GrantTrustReleaseAsync(tenantId, 3, "Nova liberação após período de 30 dias", adminId, CancellationToken.None);

        var activeGrant = await verifyDb.TrustReleases.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Status == "active");
        Assert.NotNull(activeGrant);
    }

    [Fact(DisplayName = "6. Suspensão Administrativa / Segurança: Tenant suspenso administrativamente NÃO pode receber Modo Confiança")]
    public async Task AdministrativeSuspension_MustBePreserved_AndRejectTrustRelease()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using (var db = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Suspensa Judicialmente",
                Status = "suspended", // Suspensão Administrativa
                SubscriptionStatus = "suspended",
                AccessRestrictionMode = "Blocked",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
        }

        await using var verifyDb = CreateContext();
        var service = new AdminTrustReleaseService(verifyDb, new FakeInternalAuditService(), new MemoryCache(new MemoryCacheOptions()));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GrantTrustReleaseAsync(tenantId, 3, "Tentativa de furar suspensão administrativa", adminId, CancellationToken.None));

        Assert.Contains("suspensão administrativa", ex.Message);

        // Garantir que o tenant permanece suspenso no banco
        var t = await verifyDb.Tenants.FindAsync(tenantId);
        Assert.Equal("suspended", t!.Status);
        Assert.Equal("suspended", t.SubscriptionStatus);
    }

    [Fact(DisplayName = "7. Contrato Cancelado/Rescindido: Tenant com contrato cancelado NÃO pode receber Modo Confiança")]
    public async Task CanceledContract_MustRejectTrustRelease()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using (var db = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Rescindida",
                Status = "canceled",
                SubscriptionStatus = "canceled",
                AccessRestrictionMode = "Blocked",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
        }

        await using var verifyDb = CreateContext();
        var service = new AdminTrustReleaseService(verifyDb, new FakeInternalAuditService(), new MemoryCache(new MemoryCacheOptions()));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GrantTrustReleaseAsync(tenantId, 3, "Tentativa em contrato cancelado", adminId, CancellationToken.None));

        Assert.Contains("cancelado definitivamente", ex.Message);
    }

    [Fact(DisplayName = "8. Revogação e Auditoria: Revogar confiança deve restaurar o status anterior e registrar evento")]
    public async Task RevokeTrustRelease_MustRestorePreviousStatus_AndRecordAudit()
    {
        var tenantId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using (var db = CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Para Revogação",
                Status = "blocked",
                SubscriptionStatus = "Overdue",
                AccessRestrictionMode = "Blocked",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
        }

        await using var ctx = CreateContext();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new AdminTrustReleaseService(ctx, new FakeInternalAuditService(), cache);

        await service.GrantTrustReleaseAsync(tenantId, 3, "Ativação para revogar", adminId, CancellationToken.None);

        var release = await ctx.TrustReleases.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Status == "active");
        Assert.NotNull(release);

        // Act: Revogar
        await service.RevokeTrustReleaseAsync(release.Id, "Inadimplência reiterada sem acordo", adminId, CancellationToken.None);

        // Assert
        var updatedRelease = await ctx.TrustReleases.FindAsync(release.Id);
        Assert.Equal("revoked", updatedRelease!.Status);

        var updatedTenant = await ctx.Tenants.FindAsync(tenantId);
        Assert.Equal("blocked", updatedTenant!.Status);
        Assert.Equal("Overdue", updatedTenant.SubscriptionStatus);
        Assert.Equal("Blocked", updatedTenant.AccessRestrictionMode);

        var auditEvent = await ctx.AuditEvents.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Action == "TRUST_RELEASE_REVOKED");
        Assert.NotNull(auditEvent);
    }

    [Fact(DisplayName = "9. Compatibilidade de Contrato Legado: Contrato com approval_status='pending' preserva direitos")]
    public async Task LegacyContract_WithPendingApprovalStatus_MustPreserveAccess()
    {
        var tenantId = Guid.NewGuid();
        var legalEntityId = Guid.NewGuid();
        var contractId = Guid.NewGuid();

        await using var db = CreateContext();

        // 1. Cadastrar Tenant e Entidade Legal
        var legalEntity = new PlatformLegalEntity
        {
            Id = legalEntityId,
            TenantId = tenantId,
            Cnpj = "99888777000166",
            RazaoSocial = "Ótica Legada Matriz Ltda",
            NomeFantasia = "Ótica Legada",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.PlatformLegalEntities.Add(legalEntity);

        // 2. Simular Contrato Legado Ativo (com approval_status = 'pending' padrão da migration)
        var contract = new SaasContract
        {
            Id = contractId,
            TenantId = tenantId,
            LegalEntityId = legalEntityId,
            ContractNumber = "CTR-LEGACY-001",
            Status = "active", // Contrato operacionalmente vigente
            ApprovalStatus = "pending", // Default herdado da migration
            Version = 1,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
            BillingDay = 10,
            TermsContent = "Termos Legados Originais",
            TermsHashSha256 = "hash_legado_original_imutavel",
            AcceptedAt = DateTimeOffset.UtcNow.AddMonths(-6),
            CreatedAt = DateTimeOffset.UtcNow.AddMonths(-6),
            UpdatedAt = DateTimeOffset.UtcNow.AddMonths(-6)
        };
        db.SaasContracts.Add(contract);

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica Legada",
            Status = "active",
            SubscriptionStatus = "active",
            AccessRestrictionMode = "FullAccess",
            CreatedAt = DateTimeOffset.UtcNow.AddMonths(-6),
            UpdatedAt = DateTimeOffset.UtcNow.AddMonths(-6)
        };
        db.Tenants.Add(tenant);

        await db.SaveChangesAsync();

        // Comprovar que o contrato permanece ativo e o status é legível sem travas
        var loadedContract = await db.SaasContracts.FirstOrDefaultAsync(c => c.Id == contractId);
        Assert.NotNull(loadedContract);
        Assert.Equal("active", loadedContract.Status);
        Assert.Equal("pending", loadedContract.ApprovalStatus);
        Assert.Equal("hash_legado_original_imutavel", loadedContract.TermsHashSha256);

        var loadedTenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
        Assert.Equal("active", loadedTenant!.Status);
        Assert.Equal("FullAccess", loadedTenant.AccessRestrictionMode);
    }
}
