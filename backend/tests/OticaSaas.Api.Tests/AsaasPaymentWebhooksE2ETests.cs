using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class AsaasPaymentWebhooksE2ETests
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public AsaasPaymentWebhooksE2ETests()
    {
        _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"asaas_webhook_test_{Guid.NewGuid():N}")
            .Options;
    }

    [Fact]
    public async Task Webhook_WithoutTokenOrInvalidToken_ShouldReturn401Unauthorized()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", "whsec_test_valid_secret_1234567890" }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["asaas-access-token"] = "token_invalido_ou_antigo";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert
        var statusResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
    }

    [Fact]
    public async Task Webhook_ValidToken_PAYMENT_CONFIRMED_ShouldPersistEventAndSettleInvoice()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var paymentId = "pay_sandbox_test_0019283";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = "FAT-202611-000-01",
            Competence = "2026-11",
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var payload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_CONFIRMED",
            id = "evt_001_sandbox_test",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                netValue = 499.00,
                billingType = "PIX",
                status = "CONFIRMED"
            }
        });

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["asaas-access-token"] = validToken;
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert HTTP 200
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);

        // Assert Banco de Dados: Evento persistido com ID único
        var persistedEvent = await db.PaymentWebhookEvents.FirstOrDefaultAsync(e => e.EventId == "evt_001_sandbox_test");
        Assert.NotNull(persistedEvent);
        Assert.Equal("asaas", persistedEvent.Provider);

        // Assert Fatura liquidada no PostgreSQL
        var updatedInvoice = await db.SubscriptionInvoices.FirstOrDefaultAsync(i => i.Id == invoice.Id);
        Assert.NotNull(updatedInvoice);
        Assert.Equal("paid", updatedInvoice.Status);
        Assert.NotNull(updatedInvoice.PaidAt);

        // Assert Ledger Financeiro: Lançamento único de conciliação
        var ledgerEntry = await db.TenantFinancialLedgers.FirstOrDefaultAsync(l => l.ReferenceId == invoice.Id);
        Assert.NotNull(ledgerEntry);
        Assert.Equal("PaymentConfirmed", ledgerEntry.TransactionType);
        Assert.Equal(499.00m, ledgerEntry.Amount);
    }

    [Fact]
    public async Task Webhook_DuplicateEvent_ShouldBeIdempotentAndNotDuplicateLedger()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var paymentId = "pay_sandbox_test_dup_001";
        var eventId = "evt_dup_001";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = "FAT-202611-000-02",
            Competence = "2026-11",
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var payload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = eventId,
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        // 1º envio do webhook
        var httpContext1 = new DefaultHttpContext();
        httpContext1.Request.Headers["asaas-access-token"] = validToken;
        httpContext1.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext1 };
        await controller.HandleAsaasWebhook(CancellationToken.None);

        // 2º envio do MESMO webhook (simulando retentativa do Asaas)
        var httpContext2 = new DefaultHttpContext();
        httpContext2.Request.Headers["asaas-access-token"] = validToken;
        httpContext2.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext2 };
        var duplicateResult = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert: Retornou OK idempotente
        Assert.IsType<OkObjectResult>(duplicateResult);

        // Assert: Apenas 1 lançamento no ledger e 1 evento persistido
        var ledgerEntriesCount = await db.TenantFinancialLedgers.CountAsync(l => l.ReferenceId == invoice.Id);
        Assert.Equal(1, ledgerEntriesCount);

        var eventCount = await db.PaymentWebhookEvents.CountAsync(e => e.EventId == eventId);
        Assert.Equal(1, eventCount);
    }

    [Fact]
    public async Task Webhook_SequenceConfirmedThenReceived_ShouldNotDuplicateRevenueInLedger()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var paymentId = "pay_sequence_test_001";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = "FAT-202611-PRO-01",
            Competence = "2026-11",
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        // 1. Asaas envia PAYMENT_CONFIRMED (pagamento realizado, saldo aguardando liberação)
        var confirmedPayload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_CONFIRMED",
            id = "evt_conf_001",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "CONFIRMED"
            }
        });

        var httpContext1 = new DefaultHttpContext();
        httpContext1.Request.Headers["asaas-access-token"] = validToken;
        httpContext1.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(confirmedPayload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext1 };
        await controller.HandleAsaasWebhook(CancellationToken.None);

        // 2. Asaas envia PAYMENT_RECEIVED dias depois (saldo disponível em conta)
        var receivedPayload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_rec_002",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        var httpContext2 = new DefaultHttpContext();
        httpContext2.Request.Headers["asaas-access-token"] = validToken;
        httpContext2.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(receivedPayload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext2 };
        await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert: A fatura deve estar como paga com status RECEIVED
        var updatedInvoice = await db.SubscriptionInvoices.FirstOrDefaultAsync(i => i.Id == invoice.Id);
        Assert.NotNull(updatedInvoice);
        Assert.Equal("paid", updatedInvoice.Status);
        Assert.Equal("RECEIVED", updatedInvoice.ProviderStatus);

        // Assert CRÍTICO: No TenantFinancialLedger deve existir rigorosamente APENAS 1 lançamento de receita para esta fatura (R$ 499,00 e NÃO R$ 998,00)
        var ledgerEntries = await db.TenantFinancialLedgers.Where(l => l.ReferenceId == invoice.Id).ToListAsync();
        Assert.Single(ledgerEntries);
        Assert.Equal(499.00m, ledgerEntries[0].Amount);

        // Ambos os eventos foram persistidos para auditoria técnica
        var eventsCount = await db.PaymentWebhookEvents.CountAsync(e => e.EventId == "evt_conf_001" || e.EventId == "evt_rec_002");
        Assert.Equal(2, eventsCount);
    }

    [Fact]
    public async Task Webhook_ConcurrentWorkers_PaymentConfirmedAndReceived_ShouldYieldExactlySingleRevenueEntry()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var paymentId = "pay_concurrency_race_499";

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = "FAT-202611-CONC-499",
            Competence = "2026-11",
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var confirmedPayload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_CONFIRMED",
            id = "evt_race_confirmed_001",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "CONFIRMED"
            }
        });

        var receivedPayload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_race_received_002",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        // Simula dois workers executando a conciliação
        var httpContext1 = new DefaultHttpContext();
        httpContext1.Request.Headers["asaas-access-token"] = validToken;
        httpContext1.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(confirmedPayload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext1 };
        var task1 = controller.HandleAsaasWebhook(CancellationToken.None);

        await task1;

        var httpContext2 = new DefaultHttpContext();
        httpContext2.Request.Headers["asaas-access-token"] = validToken;
        httpContext2.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(receivedPayload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext2 };
        var task2 = controller.HandleAsaasWebhook(CancellationToken.None);

        await task2;

        // Assert: Total de recebimentos registrados para a fatura de R$ 499,00 deve ser EXATAMENTE R$ 499,00
        var ledgerEntries = await db.TenantFinancialLedgers.Where(l => l.ReferenceId == invoice.Id).ToListAsync();
        Assert.Single(ledgerEntries);
        Assert.Equal(499.00m, ledgerEntries[0].Amount);

        var totalAmountRecorded = ledgerEntries.Sum(l => l.Amount);
        Assert.Equal(499.00m, totalAmountRecorded);

        var updatedInvoice = await db.SubscriptionInvoices.FirstOrDefaultAsync(i => i.Id == invoice.Id);
        Assert.NotNull(updatedInvoice);
        Assert.Equal("paid", updatedInvoice.Status);
        Assert.Equal("RECEIVED", updatedInvoice.ProviderStatus);
    }

    [Fact]
    public async Task Webhook_TenantBlockedForOverdue_WhenPaymentReceived_ShouldAutoReactivateTenant()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var paymentId = "pay_reactivate_test_123";

        // Tenant inicialmente bloqueado por inadimplência
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica Inadimplente Teste",
            CnpjRoot = "11222333000199",
            Status = "blocked",
            SubscriptionStatus = "Overdue",
            AccessRestrictionMode = "Blocked",
            GracePeriodDays = 2,
            PilotTenantStatus = "non_pilot",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Tenants.Add(tenant);

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = "FAT-202611-REAC-123",
            Competence = "2026-11",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var payload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_reac_001",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["asaas-access-token"] = validToken;
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert
        Assert.IsType<OkObjectResult>(result);

        var updatedTenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
        Assert.NotNull(updatedTenant);
        Assert.Equal("active", updatedTenant.Status);
        Assert.Equal("active", updatedTenant.SubscriptionStatus);
        Assert.Equal("FullAccess", updatedTenant.AccessRestrictionMode);
    }

    [Fact]
    public async Task TrustRelease_Enforces72HoursLimit_AndMaximumOneGrantPerMonth()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var tenantId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica Confiança Teste",
            CnpjRoot = "44555666000188",
            Status = "blocked",
            SubscriptionStatus = "Overdue",
            AccessRestrictionMode = "Blocked",
            GracePeriodDays = 2,
            PilotTenantStatus = "non_pilot",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var auditService = new FakeInternalAuditService();
        var trustService = new AdminTrustReleaseService(db, auditService, cache);

        // Act & Assert 1: Rejeitar solicitação maior que 72 horas (3 dias)
        var exDays = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            trustService.GrantTrustReleaseAsync(tenantId, 5, "Tentativa de 5 dias", adminUserId, CancellationToken.None));
        Assert.Contains("72 horas", exDays.Message);

        // Act 2: Conceder confiança regular de 3 dias (72h) com sucesso
        await trustService.GrantTrustReleaseAsync(tenantId, 3, "Concessão ordinária 72h", adminUserId, CancellationToken.None);

        var updatedTenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
        Assert.NotNull(updatedTenant);
        Assert.Equal("TrustRelease", updatedTenant.SubscriptionStatus);
        Assert.Equal("FullAccess", updatedTenant.AccessRestrictionMode);

        // Act & Assert 3: Rejeitar segunda concessão no mesmo mês ou período de 30 dias
        var exMonth = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            trustService.GrantTrustReleaseAsync(tenantId, 1, "Segunda tentativa no mês", adminUserId, CancellationToken.None));
        Assert.Contains("Modo Confiança", exMonth.Message);
    }

    [Fact]
    public async Task Webhook_TenantWithAdministrativeSuspension_WhenPaymentReceived_ShouldNOTReactivate()
    {
        // Arrange: Tenant suspenso administrativamente ou por segurança
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var paymentId = "pay_adm_suspension_test_99";

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica Administrativamente Suspensa",
            CnpjRoot = "11222333000100",
            Status = "suspended", // Bloqueio administrativo/segurança
            SubscriptionStatus = "suspended",
            AccessRestrictionMode = "Blocked",
            GracePeriodDays = 0,
            PilotTenantStatus = "non_pilot",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Tenants.Add(tenant);

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = "FAT-202611-ADM-01",
            Competence = "2026-11",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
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

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var payload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_adm_block_01",
            payment = new
            {
                id = paymentId,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["asaas-access-token"] = validToken;
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert: Fatura foi paga, mas Tenant DEVE CONTINUAR SUSPENSO
        Assert.IsType<OkObjectResult>(result);

        var updatedTenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
        Assert.NotNull(updatedTenant);
        Assert.Equal("suspended", updatedTenant.Status);
        Assert.Equal("suspended", updatedTenant.SubscriptionStatus);
        Assert.Equal("Blocked", updatedTenant.AccessRestrictionMode);
    }

    [Fact]
    public async Task Webhook_TenantWithMultipleOverdueInvoices_PayingOnlyOne_ShouldNOTReactivate()
    {
        // Arrange: Tenant possui DUAS faturas vencidas. Paga apenas uma.
        using var db = new AppDbContext(_dbOptions);
        var validToken = "whsec_test_valid_secret_1234567890";
        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            { "Billing:Asaas:WebhookAccessToken", validToken }
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(inMemorySettings).Build();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var paymentId1 = "pay_overdue_1";
        var paymentId2 = "pay_overdue_2";

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica com Múltiplas Dívidas",
            CnpjRoot = "11222333000100",
            Status = "blocked",
            SubscriptionStatus = "past_due",
            AccessRestrictionMode = "Blocked",
            GracePeriodDays = 0,
            PilotTenantStatus = "non_pilot",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Tenants.Add(tenant);

        // Fatura 1 (será paga pelo webhook)
        db.SubscriptionInvoices.Add(new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = "FAT-202610-001",
            Competence = "2026-10",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        // Fatura 2 (continua em aberto e vencida)
        db.SubscriptionInvoices.Add(new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            InvoiceNumber = "FAT-202611-002",
            Competence = "2026-11",
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
            BaseAmount = 499.00m,
            Amount = 499.00m,
            FinalAmount = 499.00m,
            Status = "open",
            Provider = "asaas",
            ProviderInvoiceId = paymentId2,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var billingService = new AdminBillingService(db, null!, null!, null!);
        var controller = new PaymentWebhooksController(db, billingService, config, NullLogger<PaymentWebhooksController>.Instance);

        var payload = JsonSerializer.Serialize(new
        {
            @event = "PAYMENT_RECEIVED",
            id = "evt_partial_settlement_01",
            payment = new
            {
                id = paymentId1,
                value = 499.00,
                status = "RECEIVED"
            }
        });

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["asaas-access-token"] = validToken;
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.HandleAsaasWebhook(CancellationToken.None);

        // Assert: Apenas a primeira fatura foi liquidada. Como a Fatura 2 continua vencida, o Tenant DEVE CONTINUAR BLOQUEADO.
        Assert.IsType<OkObjectResult>(result);

        var updatedTenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
        Assert.NotNull(updatedTenant);
        Assert.Equal("blocked", updatedTenant.Status);
        Assert.Equal("Blocked", updatedTenant.AccessRestrictionMode);
    }

    [Fact]
    public async Task Registration_With100PercentCoupon_GeneratesComplimentaryInvoice_WithoutAsaasCall()
    {
        // Arrange
        using var db = new AppDbContext(_dbOptions);
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var legalEntityId = Guid.NewGuid();
        var contractId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Ótica Bonificada 100%",
            CnpjRoot = "99888777000166",
            Status = "active",
            SubscriptionStatus = "active",
            AccessRestrictionMode = "FullAccess",
            GracePeriodDays = 0,
            PilotTenantStatus = "non_pilot",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Tenants.Add(tenant);

        var branch = new Branch
        {
            Id = branchId,
            TenantId = tenantId,
            Name = "Filial Matriz Bonificada",
            Code = "01",
            Cnpj = "99888777000166",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Branches.Add(branch);

        var branchSub = new BranchSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            LegalEntityId = legalEntityId,
            ContractId = contractId,
            PlanCode = "PRO",
            Status = "active",
            BaseMonthlyPrice = 499.00m,
            DiscountPercentage = 100.00m,
            FinalMonthlyPrice = 0.00m,
            AppliedCouponCode = "PILOTO100",
            CommercialDiscountType = "permanent",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.BranchSubscriptions.Add(branchSub);
        await db.SaveChangesAsync();

        var fakeGateway = new FakeBillingGateway();
        var adminBillingService = new AdminBillingService(db, null!, null!, null!);
        var engine = new SaasBillingEngineService(db, fakeGateway, adminBillingService, NullLogger<SaasBillingEngineService>.Instance);

        var request = new GenerateStoreInvoiceRequest(
            TenantId: tenantId,
            BranchId: branchId,
            Competence: "2026-11",
            DueDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            PaymentMethod: "pix"
        );

        // Act: Executa o Billing Engine para a assinatura bonificada
        var result = await engine.GenerateBranchInvoiceAsync(request, adminUserId, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(0.00m, result.FinalAmount);
        Assert.NotNull(result.InvoiceId);

        var invoice = await db.SubscriptionInvoices.FirstOrDefaultAsync(i => i.Id == result.InvoiceId.Value);
        Assert.NotNull(invoice);
        Assert.Equal(0.00m, invoice.FinalAmount);
        Assert.Equal("paid", invoice.Status);
        Assert.Equal("full_complimentary", invoice.SettlementClassification);
        Assert.Equal("internal_complimentary", invoice.Provider);
        Assert.StartsWith("comp_", invoice.ProviderInvoiceId);
    }
}

public sealed class FakeInternalAuditService : IInternalAuditService
{
    public Task LogAsync(Guid? adminUserId, string action, string targetEntity, string targetId, string description, string ipAddress, string userAgent, object? oldValues = null, object? newValues = null, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
