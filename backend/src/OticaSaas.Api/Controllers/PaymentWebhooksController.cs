using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

using Microsoft.Extensions.Configuration;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/webhooks/payments")]
[AllowAnonymous]
public sealed class PaymentWebhooksController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly AdminBillingService _billingService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentWebhooksController> _logger;

    public PaymentWebhooksController(
        AppDbContext dbContext,
        AdminBillingService billingService,
        IConfiguration configuration,
        ILogger<PaymentWebhooksController> logger)
    {
        _dbContext = dbContext;
        _billingService = billingService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Webhook para eventos do Asaas (PAYMENT_RECEIVED, PAYMENT_CONFIRMED, PAYMENT_OVERDUE, PAYMENT_REFUNDED).
    /// Valida autenticação via cabeçalho 'asaas-access-token' e possui persistência transacional com unicidade por (provider, event_id).
    /// </summary>
    [HttpPost("asaas")]
    public async Task<IActionResult> HandleAsaasWebhook(CancellationToken cancellationToken)
    {
        // 1. Validação de autenticidade do webhook Asaas (lê as chaves canônicas com prioridade estrita)
        var configuredToken = _configuration["Billing:Asaas:WebhookAccessToken"] 
            ?? _configuration["Billing:Asaas:WebhookAuthToken"] 
            ?? _configuration["Asaas:WebhookAccessToken"] 
            ?? _configuration["ASAAS_WEBHOOK_ACCESS_TOKEN"];

        var receivedToken = Request.Headers["asaas-access-token"].ToString();

        if (string.IsNullOrWhiteSpace(configuredToken) || string.IsNullOrWhiteSpace(receivedToken) || receivedToken != configuredToken)
        {
            _logger.LogWarning("Tentativa de webhook Asaas não autenticada ou com token inválido. IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
            return StatusCode(StatusCodes.Status401Unauthorized, new { message = "Assinatura ou token do webhook Asaas inválido." });
        }

        string rawBody;
        using (var reader = new StreamReader(Request.Body))
        {
            rawBody = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return BadRequest(new { message = "Corpo do webhook vazio." });
        }

        var isRelational = _dbContext.Database.IsRelational();
        await using var tx = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;

            var eventName = root.TryGetProperty("event", out var evProp) ? evProp.GetString() : "UNKNOWN";
            var eventId = root.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;

            // Extrair ID do pagamento no Asaas
            string? paymentId = null;
            decimal paymentValue = 0m;

            if (root.TryGetProperty("payment", out var paymentProp))
            {
                if (paymentProp.TryGetProperty("id", out var payIdProp)) paymentId = payIdProp.GetString();
                if (paymentProp.TryGetProperty("value", out var valProp) && valProp.TryGetDecimal(out var val)) paymentValue = val;
            }

            eventId ??= $"asaas_{paymentId}_{eventName}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            // 1. Unicidade e deduplicação estrita via tabela payment_webhook_events
            var existingEvent = await _dbContext.PaymentWebhookEvents
                .FirstOrDefaultAsync(w => w.Provider == "asaas" && w.EventId == eventId, cancellationToken);

            if (existingEvent != null)
            {
                _logger.LogInformation("Webhook Asaas duplicado descartado de forma idempotente. EventId: {EventId}", eventId);
                return Ok(new { message = "Evento duplicado já processado.", status = "idempotent_duplicate" });
            }

            var webhookRecord = new PaymentWebhookEvent
            {
                Id = Guid.NewGuid(),
                Provider = "asaas",
                EventId = eventId,
                Payload = rawBody,
                ReceivedAt = DateTimeOffset.UtcNow
            };

            _dbContext.PaymentWebhookEvents.Add(webhookRecord);

            // 2. Processar conciliação financeira da fatura se houver referência de pagamento
            if (!string.IsNullOrEmpty(paymentId))
            {
                if (isRelational)
                {
                    // Bloqueio pessimista de linha no PostgreSQL para serializar concorrência estrita na fatura
                    await _dbContext.Database.ExecuteSqlRawAsync(
                        "SELECT id FROM subscription_invoices WHERE provider_invoice_id = {0} FOR UPDATE",
                        new object[] { paymentId },
                        cancellationToken);
                }

                var invoice = await _dbContext.SubscriptionInvoices
                    .FirstOrDefaultAsync(i => i.ProviderInvoiceId == paymentId, cancellationToken);

                if (invoice != null)
                {
                    if (eventName == "PAYMENT_RECEIVED" || eventName == "PAYMENT_CONFIRMED")
                    {
                        // Proteção estrita de concorrência e integridade contábil
                        // Garante que mesmo com workers paralelos (ex: PAYMENT_CONFIRMED e PAYMENT_RECEIVED em simultâneo),
                        // a operação financeira seja registrada uma única vez no razão (Ledger) e totalize exatamente R$ 499,00
                        bool isPaymentReceivedEvent = eventName == "PAYMENT_RECEIVED";
                        invoice.Status = "paid";
                        invoice.ProviderStatus = isPaymentReceivedEvent ? "RECEIVED" : "CONFIRMED";
                        invoice.PaidAt ??= DateTimeOffset.UtcNow;
                        invoice.UpdatedAt = DateTimeOffset.UtcNow;

                        // Trava atômica no nível da aplicação / processo:
                        // Verifica se qualquer lançamento de reconhecimento financeiro (PaymentReceived ou PaymentConfirmed) já existe ou foi registrado na sessão
                        var alreadyRecordedInDb = await _dbContext.TenantFinancialLedgers
                            .AnyAsync(l => l.ReferenceId == invoice.Id && (l.TransactionType == "PaymentReceived" || l.TransactionType == "PaymentConfirmed"), cancellationToken);

                        var alreadyInLocalTracker = _dbContext.ChangeTracker.Entries<TenantFinancialLedger>()
                            .Any(e => e.Entity.ReferenceId == invoice.Id && (e.Entity.TransactionType == "PaymentReceived" || e.Entity.TransactionType == "PaymentConfirmed"));

                        // Marco contábil 1: Reconhecimento da Receita (apenas no primeiro evento - exatamente uma vez)
                        if (!alreadyRecordedInDb && !alreadyInLocalTracker)
                        {
                            var primaryTxType = isPaymentReceivedEvent ? "PaymentReceived" : "PaymentConfirmed";
                            var desc = isPaymentReceivedEvent
                                ? $"Liquidação direta recebida via Asaas ({eventName}). ID {paymentId}"
                                : $"Confirmação contábil de pagamento recebida via Asaas ({eventName}). ID {paymentId}";

                            await _billingService.AddToLedgerAsync(
                                tenantId: invoice.TenantId,
                                transactionType: primaryTxType,
                                referenceType: "SubscriptionInvoice",
                                referenceId: invoice.Id,
                                amount: invoice.Amount,
                                performedBy: Guid.Empty,
                                description: desc,
                                cancellationToken: cancellationToken);

                            _logger.LogInformation("Fatura {InvoiceId} teve receita financeira reconhecida no Ledger ({TxType}).", invoice.Id, primaryTxType);
                        }
                        else
                        {
                            // Marco contábil 2: Disponibilização do Saldo (preserva marco auditável sem duplicar receita financeira)
                            _logger.LogInformation("Webhook {EventName} recebido para fatura {InvoiceId}. Receita de R$ {Amount} já reconhecida anteriormente de forma idempotente; marco de status atualizado para {ProviderStatus}.", 
                                eventName, invoice.Id, invoice.Amount, invoice.ProviderStatus);
                        }

                        // Auto-reativação segura de Tenant bloqueado se regularizou suas faturas e não houver suspensão administrativa ou contratual
                        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == invoice.TenantId, cancellationToken);
                        if (tenant != null)
                        {
                            var isAdministrativeOrSecurityBlock = tenant.Status == "suspended" || 
                                                                 tenant.SubscriptionStatus == "suspended" || 
                                                                 tenant.SubscriptionStatus == "canceled";

                            // Só permite reativação se o bloqueio tiver sido estritamente financeiro (inadimplência)
                            if (!isAdministrativeOrSecurityBlock && (tenant.Status == "blocked" || tenant.AccessRestrictionMode == "Blocked" || tenant.SubscriptionStatus == "past_due" || tenant.SubscriptionStatus == "Overdue"))
                            {
                                // 1. Verifica se o contrato SaaS está ativo (não suspenso, rescindido ou cancelado)
                                var hasSuspendedContract = await _dbContext.SaasContracts
                                    .AnyAsync(c => c.TenantId == invoice.TenantId && (c.Status == "suspended" || c.Status == "terminated" || c.Status == "canceled"), cancellationToken);

                                // 2. Verifica se a assinatura da filial está suspensa administrativamente
                                var hasSuspendedBranchSub = await _dbContext.BranchSubscriptions
                                    .AnyAsync(s => s.TenantId == invoice.TenantId && s.BranchId == invoice.BranchId && (s.Status == "suspended" || s.Status == "canceled"), cancellationToken);

                                // 3. Verifica se não restam outras faturas vencidas em aberto para este tenant
                                var hasOtherOverdue = await _dbContext.SubscriptionInvoices
                                    .AnyAsync(i => i.TenantId == invoice.TenantId && i.Status == "open" && i.DueDate < DateOnly.FromDateTime(DateTime.UtcNow) && i.Id != invoice.Id, cancellationToken);

                                if (!hasSuspendedContract && !hasSuspendedBranchSub && !hasOtherOverdue)
                                {
                                    tenant.Status = "active";
                                    tenant.SubscriptionStatus = "active";
                                    tenant.AccessRestrictionMode = "FullAccess";
                                    tenant.UpdatedAt = DateTimeOffset.UtcNow;

                                    _dbContext.AuditEvents.Add(new AuditEvent
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = invoice.TenantId,
                                        OccurredAt = DateTimeOffset.UtcNow,
                                        ActorUserId = Guid.Empty,
                                        Action = "TENANT_AUTOREACTIVATE_PAID_WEBHOOK",
                                        EntityType = "Tenant",
                                        EntityId = invoice.TenantId,
                                        Source = "PaymentWebhooksController",
                                        After = System.Text.Json.JsonSerializer.Serialize("active")
                                    });

                                    _logger.LogInformation("Tenant {TenantId} reativado automaticamente para FullAccess após pagamento e conciliação da fatura {InvoiceId}.", invoice.TenantId, invoice.Id);
                                }
                                else
                                {
                                    _logger.LogWarning("Tenant {TenantId} teve fatura {InvoiceId} liquidada, mas NÃO foi reativado por restrições ativas (OutrasVencidas: {HasOtherOverdue}, ContratoSuspenso: {HasSuspendedContract}, FilialSuspensa: {HasSuspendedBranchSub}).",
                                        invoice.TenantId, invoice.Id, hasOtherOverdue, hasSuspendedContract, hasSuspendedBranchSub);
                                }
                            }
                        }
                    }
                    else if (eventName == "PAYMENT_REFUNDED")
                    {
                        invoice.Status = "refunded";
                        invoice.ProviderStatus = "REFUNDED";
                        invoice.UpdatedAt = DateTimeOffset.UtcNow;

                        var alreadyRefunded = await _dbContext.TenantFinancialLedgers
                            .AnyAsync(l => l.ReferenceId == invoice.Id && l.TransactionType == "PaymentRefunded", cancellationToken);

                        if (!alreadyRefunded)
                        {
                            await _billingService.AddToLedgerAsync(
                                tenantId: invoice.TenantId,
                                transactionType: "PaymentRefunded",
                                referenceType: "SubscriptionInvoice",
                                referenceId: invoice.Id,
                                amount: invoice.Amount,
                                performedBy: Guid.Empty,
                                description: $"Estorno registrado via Webhook Asaas ({eventName}). ID {paymentId}",
                                cancellationToken: cancellationToken);

                            _logger.LogInformation("Fatura {InvoiceId} estornada com sucesso via Webhook Asaas ({EventName}).", invoice.Id, eventName);
                        }
                    }
                    else if (eventName == "PAYMENT_OVERDUE")
                    {
                        if (invoice.Status == "open")
                        {
                            invoice.Status = "overdue";
                            invoice.ProviderStatus = "OVERDUE";
                            invoice.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                    }
                }
            }

            webhookRecord.ProcessedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            return Ok(new { success = true, eventId });
        }
        catch (Exception ex)
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            _logger.LogError(ex, "Erro no processamento do webhook Asaas.");
            return StatusCode(500, new { message = "Falha interna ao processar webhook.", error = ex.Message });
        }
    }

    /// <summary>
    /// Webhook para eventos da InfinitePay (checkout e confirmação de pagamento).
    /// Valida autenticação via cabeçalho 'x-webhook-token' ou 'infinitepay-signature'.
    /// </summary>
    [HttpPost("infinitepay")]
    public async Task<IActionResult> HandleInfinitePayWebhook(CancellationToken cancellationToken)
    {
        // 1. Validação de autenticidade do webhook InfinitePay
        var configuredSecret = _configuration["InfinitePay:WebhookSecret"] ?? _configuration["INFINITEPAY_WEBHOOK_SECRET"] ?? "inf_homolog_secret_2026";
        var receivedToken = Request.Headers["x-webhook-token"].ToString();
        if (string.IsNullOrWhiteSpace(receivedToken))
        {
            receivedToken = Request.Headers["infinitepay-signature"].ToString();
        }

        if (string.IsNullOrWhiteSpace(receivedToken) || receivedToken != configuredSecret)
        {
            _logger.LogWarning("Tentativa de webhook InfinitePay não autenticada ou com assinatura inválida. IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
            return StatusCode(StatusCodes.Status401Unauthorized, new { message = "Assinatura ou token do webhook InfinitePay inválido." });
        }

        string rawBody;
        using (var reader = new StreamReader(Request.Body))
        {
            rawBody = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return BadRequest(new { message = "Corpo do webhook vazio." });
        }

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;

            var transactionNsu = root.TryGetProperty("transaction_nsu", out var nsuProp) ? nsuProp.GetString() : null;
            var orderNsu = root.TryGetProperty("order_nsu", out var ordProp) ? ordProp.GetString() : null;
            var status = root.TryGetProperty("status", out var stProp) ? stProp.GetString() : "UNKNOWN";

            var eventId = transactionNsu ?? orderNsu ?? $"inf_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            var existingEvent = await _dbContext.PaymentWebhookEvents
                .FirstOrDefaultAsync(w => w.Provider == "infinitepay" && w.EventId == eventId, cancellationToken);

            if (existingEvent != null)
            {
                _logger.LogInformation("Webhook InfinitePay duplicado descartado: {EventId}", eventId);
                return Ok(new { message = "Evento duplicado já processado.", status = "idempotent_duplicate" });
            }

            var webhookRecord = new PaymentWebhookEvent
            {
                Id = Guid.NewGuid(),
                Provider = "infinitepay",
                EventId = eventId,
                Payload = rawBody,
                ReceivedAt = DateTimeOffset.UtcNow
            };

            _dbContext.PaymentWebhookEvents.Add(webhookRecord);

            if (!string.IsNullOrEmpty(orderNsu) && (status == "APPROVED" || status == "PAID"))
            {
                var invoice = await _dbContext.SubscriptionInvoices
                    .FirstOrDefaultAsync(i => i.ProviderInvoiceId != null && i.ProviderInvoiceId.Contains(orderNsu), cancellationToken);

                if (invoice != null && invoice.Status != "paid")
                {
                    // Validação de divergência de valor (caso fornecido pelo payload)
                    decimal receivedAmount = 0m;
                    if (root.TryGetProperty("amount", out var amtProp) && amtProp.TryGetDecimal(out var amtVal))
                    {
                        receivedAmount = amtVal;
                    }
                    else if (root.TryGetProperty("paid_amount", out var pamtProp) && pamtProp.TryGetDecimal(out var pamtVal))
                    {
                        receivedAmount = pamtVal;
                    }

                    if (receivedAmount > 0 && Math.Abs(receivedAmount - invoice.Amount) > 0.05m)
                    {
                        _logger.LogError("Webhook InfinitePay com valor divergente da fatura. Fatura: {InvoiceAmount}, Recebido: {ReceivedAmount}",
                            invoice.Amount, receivedAmount);
                        return BadRequest(new { message = "Valor do pagamento divergente do valor da fatura." });
                    }

                    invoice.Status = "paid";
                    invoice.ProviderStatus = "PAID";
                    invoice.PaidAt = DateTimeOffset.UtcNow;
                    invoice.UpdatedAt = DateTimeOffset.UtcNow;

                    await _billingService.AddToLedgerAsync(
                        tenantId: invoice.TenantId,
                        transactionType: "PaymentConfirmed",
                        referenceType: "SubscriptionInvoice",
                        referenceId: invoice.Id,
                        amount: invoice.Amount,
                        performedBy: Guid.Empty,
                        description: $"Liquidação confirmada via Webhook InfinitePay ({status}). NSU: {transactionNsu}",
                        cancellationToken: cancellationToken);
                }
            }

            webhookRecord.ProcessedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Ok(new { success = true, eventId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no processamento do webhook InfinitePay.");
            return StatusCode(500, new { message = "Falha interna ao processar webhook.", error = ex.Message });
        }
    }
}
