using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Billing;
using OticaSaas.Api.Common.Seeding;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.E2E;

/// <summary>
/// Gate 10-B: Bateria de testes de concorrência, idempotência física e governança financeira
/// executando sobre o banco PostgreSQL real e isolado 'hbvx_gate09_e2e'.
/// </summary>
public class AsaasBillingPostgresIntegrationTests : IAsyncLifetime
{
    private const string IsolatedConnStr = "Host=localhost;Port=5432;Database=hbvx_gate09_e2e;Username=postgres;Password=otica";
    private const string ValidWebhookToken = "whsec_test_valid_secret_gate10b_987654321";

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(IsolatedConnStr)
            .Options;
        return new AppDbContext(options);
    }

    public async Task InitializeAsync()
    {
        // 1. Preflight estrito de proteção contra otica_dev
        await DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(IsolatedConnStr, "Testing");

        // 2. Garantir que as óticas sintéticas existam e possuam subscription válida
        using var db = CreateDbContext();
        await Gate09SyntheticSeeder.SeedAsync(db, NullLogger.Instance);

        var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private WebApplicationFactory<Program> CreateTestFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", IsolatedConnStr);
                builder.UseSetting("Billing:Asaas:WebhookAccessToken", ValidWebhookToken);
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new System.Collections.Generic.Dictionary<string, string?>
                    {
                        { "ConnectionStrings:DefaultConnection", IsolatedConnStr },
                        { "Billing:Asaas:WebhookAccessToken", ValidWebhookToken },
                        { "Jwt:SigningKey", "test-only-ephemeral-jwt-signing-key-32bytes-minimum-2026" }
                    });
                });
                builder.ConfigureTestServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseNpgsql(IsolatedConnStr);
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
                    });

                    // Remover background services para isolar execução de webhooks
                    var hostedServiceDescriptors = services
                        .Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService))
                        .ToList();
                    foreach (var h in hostedServiceDescriptors)
                    {
                        services.Remove(h);
                    }
                });
            });
    }

    [Fact]
    public async Task AsaasWebhook_Unauthorized_WhenTokenMissingOrInvalid_Returns401()
    {
        using var factory = CreateTestFactory();
        var client = factory.CreateClient();

        var payload = new { @event = "PAYMENT_CONFIRMED", id = "evt_unauth_001" };
        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        // Sem header de autenticação
        var responseNoToken = await client.PostAsync("/api/webhooks/payments/asaas", content);
        responseNoToken.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);

        // Com token incorreto
        var reqWrongToken = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        reqWrongToken.Headers.Add("asaas-access-token", "token_completamente_errado");
        var responseWrongToken = await client.SendAsync(reqWrongToken);
        responseWrongToken.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AsaasWebhook_PAYMENT_CONFIRMED_PersistsToPostgresAndSettlesInvoice()
    {
        using var factory = CreateTestFactory();
        var client = factory.CreateClient();
        using var db = CreateDbContext();

                var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
        var branchId = Gate09SyntheticTopology.BranchA1_Id;
        var paymentId = $"pay_gate10b_{Guid.NewGuid():N}";
        var eventId = $"evt_conf_{Guid.NewGuid():N}";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = $"FAT-10B-{DateOnly.FromDateTime(DateTime.UtcNow):yyyyMM}-{paymentId.Substring(paymentId.Length - 5)}",
            Competence = "2026-11",
            SubscriptionId = sub.Id,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            BillingCycle = "monthly",
            Currency = "BRL",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SubscriptionInvoices.Add(invoice);
        await db.SaveChangesAsync();

        var payload = new
        {
            @event = "PAYMENT_CONFIRMED",
            id = eventId,
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "CONFIRMED"
            }
        };

        var req = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("asaas-access-token", ValidWebhookToken);

        var res = await client.SendAsync(req);
        res.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 1. Validar registro em payment_webhook_events
        var webhookEvent = await db.PaymentWebhookEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Provider == "asaas" && w.EventId == eventId);
        webhookEvent.Should().NotBeNull();
        webhookEvent!.ProcessedAt.Should().NotBeNull();

        // 2. Validar baixa na fatura SubscriptionInvoice
        var updatedInvoice = await db.SubscriptionInvoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == invoice.Id);
        updatedInvoice!.Status.Should().Be("paid");
        updatedInvoice.ProviderStatus.Should().Be("CONFIRMED");
        updatedInvoice.PaidAt.Should().NotBeNull();

        // 3. Validar lançamento financeiro no Ledger (Exatamente 1 lançamento)
        var ledgers = await db.TenantFinancialLedgers
            .AsNoTracking()
            .Where(l => l.ReferenceId == invoice.Id)
            .ToListAsync();
        ledgers.Should().HaveCount(1);
        ledgers[0].Amount.Should().Be(499.00m);
        ledgers[0].TransactionType.Should().Be("PaymentConfirmed");
    }

    [Fact]
    public async Task AsaasWebhook_PhysicalIdempotency_DuplicateEvent_DiscardedGracefullyWithoutDuplicateLedger()
    {
        using var factory = CreateTestFactory();
        var client = factory.CreateClient();
        using var db = CreateDbContext();

                var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
        var branchId = Gate09SyntheticTopology.BranchA1_Id;
        var paymentId = $"pay_idem_{Guid.NewGuid():N}";
        var eventId = $"evt_idem_{Guid.NewGuid():N}";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = $"FAT-IDEM-{DateOnly.FromDateTime(DateTime.UtcNow):yyyyMM}-{paymentId.Substring(paymentId.Length - 5)}",
            Competence = "2026-11",
            SubscriptionId = sub.Id,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            BillingCycle = "monthly",
            Currency = "BRL",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SubscriptionInvoices.Add(invoice);
        await db.SaveChangesAsync();

        var payload = new
        {
            @event = "PAYMENT_CONFIRMED",
            id = eventId,
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "CONFIRMED"
            }
        };

        // 1ª Entrega
        var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req1.Headers.Add("asaas-access-token", ValidWebhookToken);
        var res1 = await client.SendAsync(req1);
        res1.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 2ª Entrega (Duplicada intencional - retentativa do gateway)
        var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req2.Headers.Add("asaas-access-token", ValidWebhookToken);
        var res2 = await client.SendAsync(req2);
        res2.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        var body2 = await res2.Content.ReadAsStringAsync();
        body2.Should().Contain("idempotent_duplicate");

        // 1 único evento persistido
        var eventCount = await db.PaymentWebhookEvents
            .AsNoTracking()
            .CountAsync(w => w.Provider == "asaas" && w.EventId == eventId);
        eventCount.Should().Be(1);

        // 1 único lançamento no razão
        var ledgerEntries = await db.TenantFinancialLedgers
            .AsNoTracking()
            .Where(l => l.ReferenceId == invoice.Id)
            .ToListAsync();
        ledgerEntries.Should().HaveCount(1);
        ledgerEntries.Sum(l => l.Amount).Should().Be(499.00m);
    }

    [Fact]
    public async Task AsaasWebhook_ConcurrentWorkers_PaymentConfirmedAndReceived_SingleRevenueRecordedInLedger()
    {
        using var factory = CreateTestFactory();
        var client1 = factory.CreateClient();
        var client2 = factory.CreateClient();
        using var db = CreateDbContext();

                var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
        var branchId = Gate09SyntheticTopology.BranchA1_Id;
        var paymentId = $"pay_race_{Guid.NewGuid():N}";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = $"FAT-RACE-{DateOnly.FromDateTime(DateTime.UtcNow):yyyyMM}-{paymentId.Substring(paymentId.Length - 5)}",
            Competence = "2026-11",
            SubscriptionId = sub.Id,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            BillingCycle = "monthly",
            Currency = "BRL",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SubscriptionInvoices.Add(invoice);
        await db.SaveChangesAsync();

        var payloadConfirmed = new
        {
            @event = "PAYMENT_CONFIRMED",
            id = $"evt_race_conf_{Guid.NewGuid():N}",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "CONFIRMED"
            }
        };

        var payloadReceived = new
        {
            @event = "PAYMENT_RECEIVED",
            id = $"evt_race_rec_{Guid.NewGuid():N}",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        };

        var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payloadConfirmed), Encoding.UTF8, "application/json")
        };
        req1.Headers.Add("asaas-access-token", ValidWebhookToken);

        var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payloadReceived), Encoding.UTF8, "application/json")
        };
        req2.Headers.Add("asaas-access-token", ValidWebhookToken);

        // Disparo concorrente
        var task1 = client1.SendAsync(req1);
        var task2 = client2.SendAsync(req2);

        var responses = await Task.WhenAll(task1, task2);
        responses.Should().OnlyContain(r => r.IsSuccessStatusCode);

        // Conferir que o saldo no Ledger financeiro foi reconhecido exatamente uma vez (R$ 499,00)
        var ledgerEntries = await db.TenantFinancialLedgers
            .AsNoTracking()
            .Where(l => l.ReferenceId == invoice.Id)
            .ToListAsync();

        ledgerEntries.Should().HaveCount(1);
        ledgerEntries[0].Amount.Should().Be(499.00m);
        ledgerEntries.Sum(l => l.Amount).Should().Be(499.00m);

        var finalInvoice = await db.SubscriptionInvoices
            .AsNoTracking()
            .FirstAsync(i => i.Id == invoice.Id);
        finalInvoice.Status.Should().Be("paid");
    }

    [Fact]
    public async Task AsaasWebhook_TenantBlockedForOverdue_AutoReactivates_WhenAllOverdueInvoicesPaid()
    {
        using var factory = CreateTestFactory();
        var client = factory.CreateClient();
        using var db = CreateDbContext();

                var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
        var paymentId = $"pay_reac_{Guid.NewGuid():N}";

        // Limpar faturas abertas residuais de execuções anteriores para manter o teste determinístico
        var staleOpenInvoices = await db.SubscriptionInvoices
            .Where(i => i.TenantId == tenantId && i.Status == "open")
            .ToListAsync();
        foreach (var stale in staleOpenInvoices) stale.Status = "paid";

        // Colocar tenant A em bloqueio por atraso financeiro
        var tenant = await db.Tenants.FirstAsync(t => t.Id == tenantId);
        tenant.Status = "blocked";
        tenant.SubscriptionStatus = "Overdue";
        tenant.AccessRestrictionMode = "Blocked";
        await db.SaveChangesAsync();

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = Gate09SyntheticTopology.BranchA1_Id,
            InvoiceNumber = $"FAT-REAC-{Guid.NewGuid():N}".Substring(0, 20),
            Competence = "2026-11",
            SubscriptionId = sub.Id,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            BillingCycle = "monthly",
            Currency = "BRL",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SubscriptionInvoices.Add(invoice);
        await db.SaveChangesAsync();

        var payload = new
        {
            @event = "PAYMENT_RECEIVED",
            id = $"evt_reac_{Guid.NewGuid():N}",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        };

        var req = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/payments/asaas")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("asaas-access-token", ValidWebhookToken);

        var res = await client.SendAsync(req);
        res.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // Validar auto-reativação
        var updatedTenant = await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == tenantId);
        updatedTenant.Status.Should().Be("active");
        updatedTenant.SubscriptionStatus.Should().Be("active");
        updatedTenant.AccessRestrictionMode.Should().Be("FullAccess");
    }

    [Fact]
    public async Task TrustRelease_EnforcesStrictRules_AndRestoresAccessTemporarily()
    {
        using var db = CreateDbContext();
                var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        if (sub == null)
        {
            sub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlanCode = "ENTERPRISE",
                Status = "active",
                MonthlyAmount = 499.00m,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
        }
        var gerente = await db.Users.FirstAsync(u => u.Email == Gate09SyntheticTopology.UserA_Gerente_Email);
        var adminUserId = gerente.Id;

        // Inadimplência
        var tenant = await db.Tenants.FirstAsync(t => t.Id == tenantId);
        tenant.Status = "blocked";
        tenant.SubscriptionStatus = "Overdue";
        tenant.AccessRestrictionMode = "Blocked";
        await db.SaveChangesAsync();

        // Limpar concessões de teste antigas do tenant se houver
        var oldReleases = await db.TrustReleases.Where(r => r.TenantId == tenantId).ToListAsync();
        db.TrustReleases.RemoveRange(oldReleases);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var auditService = new FakeInternalAuditService();
        var trustService = new AdminTrustReleaseService(db, auditService, cache);

        // 1. Rejeição de prazo superior a 72h (3 dias)
        var actOver72h = () => trustService.GrantTrustReleaseAsync(tenantId, 5, "Excesso de dias", adminUserId, CancellationToken.None);
        await actOver72h.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithMessage("*72 horas*");

        // 2. Concessão válida de 72h (3 dias)
        await trustService.GrantTrustReleaseAsync(tenantId, 3, "Concessão emergencial Modo Confiança", adminUserId, CancellationToken.None);

        var tenantUnderTrust = await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == tenantId);
        tenantUnderTrust.SubscriptionStatus.Should().Be("TrustRelease");
        tenantUnderTrust.AccessRestrictionMode.Should().Be("FullAccess");

        // 3. Rejeição de segunda concessão no intervalo de 30 dias (Regra anti-abuso)
        var actDuplicateGrant = () => trustService.GrantTrustReleaseAsync(tenantId, 1, "Segunda tentativa no mês", adminUserId, CancellationToken.None);
        await actDuplicateGrant.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Modo Confiança*");

        // Restaurar estado do tenant para não interferir em outros testes
        tenant.Status = "active";
        tenant.SubscriptionStatus = "active";
        tenant.AccessRestrictionMode = "FullAccess";
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task AsaasPaymentProvider_ParseWebhookAsync_ParsesPayloadAccurately()
    {
        var http = new HttpClient();
        var options = Microsoft.Extensions.Options.Options.Create(new PaymentProviderOptions
        {
            Asaas = new AsaasOptions
            {
                BaseUrl = "https://sandbox.asaas.com/api/v3",
                ApiKey = "fake_key_for_testing"
            }
        });
        var provider = new AsaasPaymentProvider(http, options, NullLogger<AsaasPaymentProvider>.Instance);

        var json = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_parse_123",
            payment = new
            {
                id = "pay_987654",
                value = 550.00,
                status = "RECEIVED",
                paymentDate = "2026-11-05"
            }
        });

        var parseReq = new ParseWebhookRequest("asaas", "{}", json);
        var res = await provider.ParseWebhookAsync(parseReq, CancellationToken.None);

        res.Success.Should().BeTrue();
        res.EventId.Should().Be("evt_parse_123");
        res.EventType.Should().Be("PAYMENT_RECEIVED");
        res.ProviderInvoiceId.Should().Be("pay_987654");
        res.Status.Should().Be("RECEIVED");
        res.Amount.Should().Be(550.00m);
    }
}

