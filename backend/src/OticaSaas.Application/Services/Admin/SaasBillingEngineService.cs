using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Admin;

public sealed record GenerateStoreInvoiceRequest(
    Guid TenantId,
    Guid BranchId,
    string Competence,
    DateOnly DueDate,
    string? PaymentMethod = "pix");

public sealed record StoreInvoiceGenerationResult(
    bool Success,
    string Message,
    Guid? InvoiceId,
    string? InvoiceNumber,
    decimal FinalAmount);

/// <summary>
/// Motor de Faturamento Enterprise SaaS HB Vision X:
/// - Faturamento por filial individual ou centralizado por grupo econômico
/// - Idempotência estrita por (TenantId, BranchId, Competência)
/// - Snapshots imutáveis de preço, plano, CNPJ e razão social
/// - Descontos progressivos de rede calculados e registrados de forma determinística
/// </summary>
public sealed class SaasBillingEngineService
{
    private readonly AppDbContext _dbContext;
    private readonly IBillingGateway _billingGateway;
    private readonly AdminBillingService _adminBillingService;
    private readonly ILogger<SaasBillingEngineService> _logger;

    public SaasBillingEngineService(
        AppDbContext dbContext,
        IBillingGateway billingGateway,
        AdminBillingService adminBillingService,
        ILogger<SaasBillingEngineService> logger)
    {
        _dbContext = dbContext;
        _billingGateway = billingGateway;
        _adminBillingService = adminBillingService;
        _logger = logger;
    }

    /// <summary>
    /// Gera a fatura mensal para uma filial específica, com idempotência e snapshots imutáveis.
    /// </summary>
    public async Task<StoreInvoiceGenerationResult> GenerateBranchInvoiceAsync(
        GenerateStoreInvoiceRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return new StoreInvoiceGenerationResult(false, "Requisição inválida.", null, null, 0);

        // 1. Normalizar competência (YYYY-MM)
        var competence = request.Competence?.Trim() ?? string.Empty;
        if (competence.Contains('/'))
        {
            var parts = competence.Split('/');
            if (parts.Length == 2) competence = $"{parts[1]}-{parts[0]}";
        }

        // 2. Idempotência: Verificar se já existe fatura gerada para esta filial nesta competência
        var existingInvoice = await _dbContext.SubscriptionInvoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i =>
                i.TenantId == request.TenantId &&
                i.BranchId == request.BranchId &&
                i.Competence == competence &&
                i.Status != "canceled",
                cancellationToken);

        if (existingInvoice != null)
        {
            _logger.LogInformation("Fatura já existente para Tenant {TenantId}, Filial {BranchId}, Competência {Competence}. Fatura: {InvoiceNumber}",
                request.TenantId, request.BranchId, competence, existingInvoice.InvoiceNumber);

            return new StoreInvoiceGenerationResult(
                true,
                $"Fatura já existente para esta competência: {existingInvoice.InvoiceNumber}.",
                existingInvoice.Id,
                existingInvoice.InvoiceNumber,
                existingInvoice.Amount);
        }

        // 3. Obter a filial e seus dados cadastrais
        var branch = await _dbContext.Branches
            .Include(b => b.Tenant)
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == request.TenantId, cancellationToken);

        if (branch == null)
        {
            return new StoreInvoiceGenerationResult(false, "Filial não encontrada para o Tenant informado.", null, null, 0);
        }

        // 4. Obter a assinatura da filial (ou criar uma se ainda não existir)
        var branchSub = await _dbContext.BranchSubscriptions
            .Include(s => s.LegalEntity)
            .FirstOrDefaultAsync(s => s.BranchId == branch.Id && s.TenantId == request.TenantId, cancellationToken);

        if (branchSub == null)
        {
            // Criar BranchSubscription inicial
            var basePrice = CommercialPlanCatalog.GetBasePrice(CommercialPlanCatalog.PlanBasic);
            branchSub = new BranchSubscription
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                BranchId = branch.Id,
                PlanCode = CommercialPlanCatalog.PlanBasic,
                BaseMonthlyPrice = basePrice,
                DiscountPercentage = 0.00m,
                FinalMonthlyPrice = basePrice,
                CurrentPeriodStart = DateOnly.FromDateTime(DateTime.UtcNow),
                CurrentPeriodEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1)),
                NextBillingDate = request.DueDate,
                Status = "active",
                NetworkStorePosition = 1
            };
            _dbContext.BranchSubscriptions.Add(branchSub);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        // 5. Aplicar expiração de descontos comerciais temporários ou decremento de ciclos
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (branchSub.CommercialDiscountExpiresAt.HasValue && branchSub.CommercialDiscountExpiresAt.Value < today)
        {
            _logger.LogInformation("Desconto comercial expirado por data para filial {BranchId}. Retornando ao preço base R$ {BasePrice}",
                branch.Id, branchSub.BaseMonthlyPrice);
            branchSub.DiscountPercentage = 0.00m;
            branchSub.FinalMonthlyPrice = branchSub.BaseMonthlyPrice;
            branchSub.CommercialDiscountType = "standard";
            branchSub.CommercialDiscountExpiresAt = null;
            branchSub.CommercialDiscountRemainingCycles = null;
        }
        else if (branchSub.CommercialDiscountRemainingCycles.HasValue)
        {
            if (branchSub.CommercialDiscountRemainingCycles.Value <= 0)
            {
                _logger.LogInformation("Ciclos de desconto comercial esgotados para filial {BranchId}. Retornando ao preço base R$ {BasePrice}",
                    branch.Id, branchSub.BaseMonthlyPrice);
                branchSub.DiscountPercentage = 0.00m;
                branchSub.FinalMonthlyPrice = branchSub.BaseMonthlyPrice;
                branchSub.CommercialDiscountType = "standard";
                branchSub.CommercialDiscountRemainingCycles = null;
            }
            else
            {
                // Decrementar ciclo após aplicar nesta fatura
                branchSub.CommercialDiscountRemainingCycles--;
                if (branchSub.CommercialDiscountRemainingCycles <= 0)
                {
                    _logger.LogInformation("Último ciclo de desconto comercial consumido para filial {BranchId}.", branch.Id);
                }
            }
        }

        // 6. Aplicar eventuais mudanças agendadas de plano se a data do ciclo foi atingida
        var pendingChanges = await _dbContext.SubscriptionScheduledChanges
            .Where(c => c.BranchSubscriptionId == branchSub.Id && c.Status == "pending")
            .ToListAsync(cancellationToken);

        foreach (var change in pendingChanges)
        {
            if (PlanTransitionEngine.ApplyScheduledChange(branchSub, change, today))
            {
                _logger.LogInformation("Mudança agendada de plano efetivada para filial {BranchId}: de {From} para {To}",
                    branch.Id, change.FromPlanCode, change.ToPlanCode);
            }
        }

        // 7. Assegurar Subscription global do Tenant para integridade referencial legada
        var tenantSub = await _dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == request.TenantId, cancellationToken);

        if (tenantSub == null)
        {
            tenantSub = new Subscription
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                Status = "active",
                PlanCode = branchSub.PlanCode,
                MonthlyAmount = branchSub.FinalMonthlyPrice,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.Subscriptions.Add(tenantSub);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        // 8. Tratamento de Faturamento e Gateway:
        // Se FinalMonthlyPrice == 0.00 (ex: 100% de desconto ou cortesia total), NÃO cria cobrança externa no gateway (Asaas/InfinitePay)
        BillingGatewayResult gatewayResult;
        bool isComplimentaryZeroInvoice = branchSub.FinalMonthlyPrice <= 0.00m;

        if (isComplimentaryZeroInvoice)
        {
            _logger.LogInformation("Mensalidade 100% bonificada (R$ 0,00) para filial {BranchId}. Dispensando cobrança externa no gateway bancário.", branch.Id);
            gatewayResult = new BillingGatewayResult
            {
                ProviderInvoiceId = $"comp_{Guid.NewGuid():N}",
                PaymentLinkUrl = string.Empty,
                BoletoUrl = string.Empty,
                PixQrCode = string.Empty,
                PixCopyPaste = string.Empty
            };
        }
        else
        {
            var requestedBillingType = string.Equals(request.PaymentMethod, "boleto", StringComparison.OrdinalIgnoreCase)
                ? "BOLETO"
                : "PIX";

            gatewayResult = await _billingGateway.CreateInvoiceAsync(
                request.TenantId,
                branchSub.FinalMonthlyPrice,
                request.DueDate,
                competence,
                cancellationToken,
                requestedBillingType);
        }

        // 9. Snapshot dos dados jurídicos
        string legalCnpj = branchSub.LegalEntity?.Cnpj ?? branch.Cnpj ?? branch.Tenant?.CnpjRoot ?? string.Empty;
        string legalRazao = branchSub.LegalEntity?.RazaoSocial ?? branch.Name;

        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{branch.Code ?? "01"}-{new Random().Next(1000, 9999)}";
        var discountAmount = Math.Round(branchSub.BaseMonthlyPrice * (branchSub.DiscountPercentage / 100.00m), 2, MidpointRounding.AwayFromZero);

        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = branch.Id,
            LegalEntityId = branchSub.LegalEntityId,
            BranchSubscriptionId = branchSub.Id,
            SubscriptionId = tenantSub.Id,
            InvoiceNumber = invoiceNumber,
            Amount = branchSub.FinalMonthlyPrice,
            Currency = "BRL",
            Status = isComplimentaryZeroInvoice ? "paid" : "open",
            PaidAt = isComplimentaryZeroInvoice ? DateTimeOffset.UtcNow : null,
            DueDate = request.DueDate,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Competence = competence,
            Provider = isComplimentaryZeroInvoice ? "internal_complimentary" : "asaas",
            SettlementClassification = isComplimentaryZeroInvoice ? "full_complimentary" : "standard_payment",
            ProviderInvoiceId = gatewayResult.ProviderInvoiceId,
            PaymentLinkUrl = gatewayResult.PaymentLinkUrl,
            BoletoUrl = gatewayResult.BoletoUrl,
            PixQrCode = gatewayResult.PixQrCode,
            PixCopyPaste = gatewayResult.PixCopyPaste,

            // Snapshots imutáveis
            BaseAmount = branchSub.BaseMonthlyPrice,
            DiscountPercentage = branchSub.DiscountPercentage,
            DiscountAmount = discountAmount,
            FinalAmount = branchSub.FinalMonthlyPrice,
            PlanCodeSnapshot = branchSub.PlanCode,
            LegalEntityCnpjSnapshot = legalCnpj,
            LegalEntityRazaoSocialSnapshot = legalRazao,
            BranchNameSnapshot = branch.Name,

            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.SubscriptionInvoices.Add(invoice);

        // Registrar no Razão financeiro auditável (TenantFinancialLedger)
        string ledgerTxType = isComplimentaryZeroInvoice ? "ComplimentaryBonusGranted" : "ChargeCreated";
        string ledgerDesc = isComplimentaryZeroInvoice
            ? $"Bonificação integral 100% filial {branch.Name} ({branchSub.PlanCode}) - Comp {competence} no valor de R$ 0,00 (Sem cobrança bancária)"
            : $"Geração de fatura filial {branch.Name} ({branchSub.PlanCode}) - Comp {competence} no valor de R$ {invoice.Amount:F2}";

        await _adminBillingService.AddToLedgerAsync(
            tenantId: request.TenantId,
            transactionType: ledgerTxType,
            referenceType: "SubscriptionInvoice",
            referenceId: invoice.Id,
            amount: invoice.Amount,
            performedBy: adminUserId,
            description: ledgerDesc,
            cancellationToken: cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new StoreInvoiceGenerationResult(
            true,
            "Fatura da filial emitida com sucesso.",
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.Amount);
    }
}
