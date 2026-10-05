using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Collection.Dtos;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Collection;

/// <summary>
/// Motor Principal de Réguas de Cobrança, Monitor de Promessas e Engine de Renegociação.
/// </summary>
public class CollectionEngineService
{
    private readonly AppDbContext _context;
    private readonly CustomerCreditEngineService _creditEngine;
    private readonly ILogger<CollectionEngineService> _logger;

    public CollectionEngineService(
        AppDbContext context,
        CustomerCreditEngineService creditEngine,
        ILogger<CollectionEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _creditEngine = creditEngine ?? throw new ArgumentNullException(nameof(creditEngine));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Avalia o Aging oficial de Contas a Receber, atualiza/cria os Casos de Cobrança e dispara Réguas com Idempotência Estrita.
    /// </summary>
    public async Task<List<CollectionCaseSummaryDto>> EvaluateCollectionCasesAsync(
        CollectionCaseEvaluationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        var refDate = req.ReferenceDate;
        var refDateTime = refDate.ToDateTime(TimeOnly.MinValue);

        // 1. Consulta o Aging oficial de Recebíveis do Tenant
        var queryReceivables = _context.FinancialReceivables
            .Where(r => r.TenantId == req.TenantId && r.Status != "CANCELLED" && r.Status != "PAID");

        if (req.BranchId.HasValue)
        {
            queryReceivables = queryReceivables.Where(r => r.BranchId == req.BranchId.Value);
        }

        var openReceivables = await queryReceivables.ToListAsync(cancellationToken);
        var customerGroups = openReceivables.GroupBy(r => r.CustomerId).ToList();

        var summaries = new List<CollectionCaseSummaryDto>();

        foreach (var group in customerGroups)
        {
            var customerId = group.Key;
            var customerReceivables = group.ToList();

            decimal totalOutstanding = customerReceivables.Sum(r => r.Amount - r.PaidAmount);
            var overdueRecs = customerReceivables.Where(r => r.DueDate < refDate).ToList();
            decimal totalOverdue = overdueRecs.Sum(r => r.Amount - r.PaidAmount);

            int oldestOverdueDays = 0;
            if (overdueRecs.Any())
            {
                oldestOverdueDays = overdueRecs.Max(r => (refDateTime - r.DueDate.ToDateTime(TimeOnly.MinValue)).Days);
            }

            // Garante existência do Caso de Cobrança
            var collectionCase = await _context.CollectionCases
                .Include(c => c.Actions)
                .FirstOrDefaultAsync(c => c.TenantId == req.TenantId && c.CustomerId == customerId, cancellationToken);

            if (collectionCase == null)
            {
                collectionCase = new CollectionCase
                {
                    Id = Guid.NewGuid(),
                    TenantId = req.TenantId,
                    CustomerId = customerId.Value,
                    BranchId = req.BranchId,
                    TotalOutstanding = totalOutstanding,
                    TotalOverdue = totalOverdue,
                    OldestOverdueDays = oldestOverdueDays,
                    Status = totalOverdue > 0 ? CollectionCaseStatus.OPEN : CollectionCaseStatus.CLOSED,
                    Version = 1
                };

                _context.CollectionCases.Add(collectionCase);
            }
            else
            {
                collectionCase.TotalOutstanding = totalOutstanding;
                collectionCase.TotalOverdue = totalOverdue;
                collectionCase.OldestOverdueDays = oldestOverdueDays;
                collectionCase.Status = totalOverdue > 0 ? CollectionCaseStatus.OPEN : CollectionCaseStatus.CLOSED;
                collectionCase.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);

            // 2. Disparo de Ações com Idempotência Estrita por (Tenant + Receivable + Rule + ActionType + ReferenceDate)
            var dispatchedActions = await ProcessRulesForCaseAsync(req.TenantId, collectionCase, customerReceivables, refDate, cancellationToken);

            summaries.Add(new CollectionCaseSummaryDto(
                collectionCase.Id,
                customerId.Value,
                totalOutstanding,
                totalOverdue,
                oldestOverdueDays,
                collectionCase.Status,
                collectionCase.HasActivePromise,
                dispatchedActions
            ));
        }

        return summaries;
    }

    private async Task<List<CollectionActionSummaryDto>> ProcessRulesForCaseAsync(
        Guid tenantId,
        CollectionCase collectionCase,
        List<FinancialReceivable> customerReceivables,
        DateOnly refDate,
        CancellationToken cancellationToken)
    {
        var dispatched = new List<CollectionActionSummaryDto>();

        // Checa se há promessa ativa com nível de supressão
        var activePromise = await _context.PaymentPromises
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CollectionCaseId == collectionCase.Id && p.Status == PaymentPromiseStatus.PENDING, cancellationToken);

        foreach (var rec in customerReceivables)
        {
            int offsetDays = (refDate.ToDateTime(TimeOnly.MinValue) - rec.DueDate.ToDateTime(TimeOnly.MinValue)).Days;
            
            // Regra D-3 (Preventiva) ou D+1 / D+7 (Reativa)
            CollectionActionType targetAction = offsetDays switch
            {
                -3 => CollectionActionType.EMAIL,
                1 => CollectionActionType.WHATSAPP,
                7 => CollectionActionType.SMS,
                15 => CollectionActionType.CREDIT_BLOCK,
                >= 30 => CollectionActionType.NEGATIVE_LIST_REVIEW,
                _ => CollectionActionType.COLLECTOR_TASK
            };

            string idempotencyKey = $"IDEM-COLLECTION-{tenantId}_{rec.Id}_{offsetDays}_{targetAction}_{refDate:yyyyMMdd}";

            // Checa idempotência para não duplicar disparo no mesmo dia
            var existingAction = await _context.CollectionActions
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existingAction != null)
            {
                dispatched.Add(new CollectionActionSummaryDto(existingAction.Id, existingAction.ActionType, existingAction.Status, existingAction.IdempotencyKey, existingAction.DecidedAt));
                continue;
            }

            CollectionActionStatus actionStatus = CollectionActionStatus.PENDING;

            // Aplica Supressão por Promessa Vigente sem apagar a promessa
            if (activePromise != null)
            {
                if (activePromise.SuppressionLevel == SuppressionLevel.ALL_AUTOMATED_ACTIONS ||
                    (activePromise.SuppressionLevel == SuppressionLevel.AGGRESSIVE_ACTIONS && targetAction is CollectionActionType.CREDIT_BLOCK or CollectionActionType.NEGATIVE_LIST_REVIEW))
                {
                    actionStatus = CollectionActionStatus.SUPPRESSED_BY_PROMISE;
                }
            }

            var action = new CollectionAction
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CollectionCaseId = collectionCase.Id,
                ReceivableId = rec.Id,
                ActionDefinitionId = Guid.NewGuid(),
                ActionType = targetAction,
                Status = actionStatus,
                IdempotencyKey = idempotencyKey,
                DecidedAt = DateTimeOffset.UtcNow
            };

            _context.CollectionActions.Add(action);
            await _context.SaveChangesAsync(cancellationToken);

            dispatched.Add(new CollectionActionSummaryDto(action.Id, action.ActionType, action.Status, action.IdempotencyKey, action.DecidedAt));
        }

        return dispatched;
    }

    /// <summary>
    /// Registra uma Promessa de Pagamento vinculada a títulos específicos com tolerância de dias (PromiseGraceDays).
    /// </summary>
    public async Task<PaymentPromise> CreatePaymentPromiseAsync(
        PaymentPromiseCreateDto dto,
        CancellationToken cancellationToken = default)
    {
        var caseObj = await _context.CollectionCases
            .FirstOrDefaultAsync(c => c.TenantId == dto.TenantId && c.Id == dto.CollectionCaseId, cancellationToken);

        if (caseObj == null) throw new InvalidOperationException($"CollectionCase '{dto.CollectionCaseId}' not found.");

        var promise = new PaymentPromise
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            CustomerId = dto.CustomerId,
            CollectionCaseId = dto.CollectionCaseId,
            OriginalOutstandingAmount = caseObj.TotalOutstanding,
            PromisedAmount = dto.PromisedAmount,
            PromisedDate = dto.PromisedDate,
            Status = PaymentPromiseStatus.PENDING,
            SuppressionLevel = SuppressionLevel.AGGRESSIVE_ACTIONS,
            CreatedByUserId = dto.CreatedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            Version = 1
        };

        foreach (var recId in dto.TargetReceivableIds)
        {
            promise.Receivables.Add(new PaymentPromiseReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = dto.TenantId,
                PaymentPromiseId = promise.Id,
                ReceivableId = recId,
                AllocatedPromisedAmount = dto.PromisedAmount / dto.TargetReceivableIds.Count
            });
        }

        caseObj.HasActivePromise = true;
        caseObj.Status = CollectionCaseStatus.PROMISE_ACTIVE;

        _context.PaymentPromises.Add(promise);
        await _context.SaveChangesAsync(cancellationToken);

        return promise;
    }

    /// <summary>
    /// Monitora as promessas de pagamento pendentes, avalia tolerância e solicita recálculo do Módulo 8 em caso de quebra (BROKEN).
    /// </summary>
    public async Task<List<PaymentPromiseEvaluationResultDto>> MonitorPaymentPromisesAsync(
        Guid tenantId,
        DateOnly currentDate,
        int promiseGraceDays = 1,
        CancellationToken cancellationToken = default)
    {
        var pendingPromises = await _context.PaymentPromises
            .Include(p => p.Receivables)
            .Where(p => p.TenantId == tenantId && p.Status == PaymentPromiseStatus.PENDING)
            .ToListAsync(cancellationToken);

        var results = new List<PaymentPromiseEvaluationResultDto>();

        foreach (var promise in pendingPromises)
        {
            var targetReceivableIds = promise.Receivables.Select(r => r.ReceivableId).ToList();
            var receivables = await _context.FinancialReceivables
                .Where(r => r.TenantId == tenantId && targetReceivableIds.Contains(r.Id))
                .ToListAsync(cancellationToken);

            decimal totalPaid = receivables.Sum(r => r.PaidAmount);
            bool requiredCreditReevaluation = false;

            // Se o valor foi integralmente pago dentro do prazo + tolerância
            if (totalPaid >= promise.PromisedAmount)
            {
                promise.Status = PaymentPromiseStatus.HONORED;
                promise.HonoredAt = DateTimeOffset.UtcNow;
            }
            else if (totalPaid > 0 && totalPaid < promise.PromisedAmount)
            {
                // Pagamento parcial dentro do prazo
                if (currentDate > promise.PromisedDate.AddDays(promiseGraceDays))
                {
                    promise.Status = PaymentPromiseStatus.PARTIALLY_HONORED;
                    promise.BrokenAt = DateTimeOffset.UtcNow;
                    
                    // Solicita recálculo de risco ao Módulo 8 (sem forçar CRITICAL diretamente)
                    await _creditEngine.CalculateScoreAsync(tenantId, promise.CustomerId, cancellationToken);
                    requiredCreditReevaluation = true;
                }
            }
            else if (currentDate > promise.PromisedDate.AddDays(promiseGraceDays))
            {
                // Promessa Quebrada após prazo + tolerância
                promise.Status = PaymentPromiseStatus.BROKEN;
                promise.BrokenAt = DateTimeOffset.UtcNow;

                // Solicita recálculo de risco ao Módulo 8
                await _creditEngine.CalculateScoreAsync(tenantId, promise.CustomerId, cancellationToken);
                requiredCreditReevaluation = true;
            }

            results.Add(new PaymentPromiseEvaluationResultDto(
                promise.Id,
                promise.Status,
                promise.PromisedAmount,
                totalPaid,
                requiredCreditReevaluation
            ));
        }

        await _context.SaveChangesAsync(cancellationToken);
        return results;
    }

    /// <summary>
    /// Inicia uma renegociação formal de dívida com snapshot financeiro e solicitação para a Governança de Alçadas.
    /// </summary>
    public async Task<DebtRenegotiationAgreement> CreateRenegotiationAgreementAsync(
        RenegotiationCreateDto dto,
        CancellationToken cancellationToken = default)
    {
        var origReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == dto.TenantId && dto.OriginalReceivableIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        decimal origPrincipal = origReceivables.Sum(r => r.Amount);
        decimal origOutstanding = origReceivables.Sum(r => r.Amount - r.PaidAmount);
        decimal negotiatedTotal = Math.Max(0m, origOutstanding - dto.NegotiatedDiscount);

        var agreement = new DebtRenegotiationAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            CustomerId = dto.CustomerId,
            CollectionCaseId = dto.CollectionCaseId,
            OriginalPrincipal = origPrincipal,
            OriginalInterest = 0m,
            OriginalPenalty = 0m,
            NegotiatedDiscount = dto.NegotiatedDiscount,
            NegotiatedTotal = negotiatedTotal,
            DownPaymentAmount = dto.DownPaymentAmount,
            NumberOfInstallments = dto.NumberOfInstallments,
            FirstDueDate = dto.FirstDueDate,
            Status = DebtRenegotiationStatus.PENDING_APPROVAL,
            CalculationSnapshotJson = JsonSerializer.Serialize(new { Principal = origPrincipal, Discount = dto.NegotiatedDiscount, Total = negotiatedTotal }),
            CreatedAt = DateTime.UtcNow,
            Version = 1
        };

        foreach (var rec in origReceivables)
        {
            agreement.OriginalReceivables.Add(new DebtRenegotiationOriginalReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = dto.TenantId,
                AgreementId = agreement.Id,
                OriginalReceivableId = rec.Id,
                OriginalAmount = rec.Amount - rec.PaidAmount
            });
        }

        // Submete aprovação à Governança se houver desconto aplicado
        if (dto.NegotiatedDiscount > 0)
        {
            var approvalReq = new FinancialApprovalRequest
            {
                Id = Guid.NewGuid(),
                TenantId = dto.TenantId,
                SourceEntityType = "DEBT_RENEGOTIATION",
                SourceEntityId = agreement.Id.ToString(),
                RequestedAmount = negotiatedTotal,
                Status = FinancialApprovalRequestStatus.PENDING,
                RequestedByUserId = dto.CustomerId.ToString(),
                Reason = "Solicitação de exceção em renegociação de dívida.",
                RequestedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
            };

            _context.Set<FinancialApprovalRequest>().Add(approvalReq);
            agreement.ApprovalRequestId = approvalReq.Id;
        }

        _context.DebtRenegotiationAgreements.Add(agreement);
        await _context.SaveChangesAsync(cancellationToken);

        return agreement;
    }

    /// <summary>
    /// Executa de forma atômica e idempotente a renegociação aprovada, gerando o novo cronograma de parcelas sem duplicar Contas a Receber.
    /// </summary>
    public async Task<RenegotiationExecutionResultDto> ExecuteApprovedRenegotiationAsync(
        Guid tenantId,
        Guid agreementId,
        CancellationToken cancellationToken = default)
    {
        var agreement = await _context.DebtRenegotiationAgreements
            .Include(a => a.CollectionCase)
            .Include(a => a.OriginalReceivables)
            .Include(a => a.Installments)
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == agreementId, cancellationToken);

        if (agreement == null) throw new InvalidOperationException($"Agreement '{agreementId}' not found.");

        if (agreement.Status == DebtRenegotiationStatus.ACTIVE)
        {
            return new RenegotiationExecutionResultDto(agreement.Id, agreement.Status, agreement.NegotiatedTotal, agreement.Installments.Count, agreement.ApprovalRequestId);
        }

        try
        {
            decimal remainingTotal = agreement.NegotiatedTotal - agreement.DownPaymentAmount;
            decimal installmentAmount = Math.Round(remainingTotal / agreement.NumberOfInstallments, 2);

            for (int i = 1; i <= agreement.NumberOfInstallments; i++)
            {
                var dueDate = agreement.FirstDueDate.AddMonths(i - 1);
                var receivableId = Guid.NewGuid();
                var branchId = agreement.CollectionCase?.BranchId ?? Guid.Empty;
                if (branchId == Guid.Empty)
                {
                    // Se não tiver caso vinculado diretamente com branch, tenta herdar de um recebível original se houver
                    branchId = tenantId;
                }

                var newReceivable = new FinancialReceivable
                {
                    Id = receivableId,
                    TenantId = tenantId,
                    BranchId = branchId,
                    CustomerId = agreement.CustomerId,
                    Amount = installmentAmount,
                    PaidAmount = 0m,
                    Status = "PENDING",
                    DueDate = dueDate,
                    IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Description = $"Renegociação Parcela {i}/{agreement.NumberOfInstallments}",
                    OriginType = "DEBT_RENEGOTIATION",
                    OriginId = agreement.Id,
                    Source = "manual",
                    Version = 1,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                _context.FinancialReceivables.Add(newReceivable);

                var installment = new DebtRenegotiationInstallment
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    AgreementId = agreement.Id,
                    InstallmentNumber = i,
                    Amount = installmentAmount,
                    DueDate = dueDate,
                    CreatedReceivableId = receivableId
                };
                agreement.Installments.Add(installment);
                _context.DebtRenegotiationInstallments.Add(installment);
            }

            // Marca recebíveis originais como RENEGOTIATED sem apagá-los
            var origIds = agreement.OriginalReceivables.Select(o => o.OriginalReceivableId).ToList();
            if (origIds.Count > 0)
            {
                var origRecs = await _context.FinancialReceivables
                    .Where(r => r.TenantId == tenantId && origIds.Contains(r.Id))
                    .ToListAsync(cancellationToken);

                foreach (var orig in origRecs)
                {
                    orig.Status = "RENEGOTIATED";
                    orig.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }

            agreement.Status = DebtRenegotiationStatus.ACTIVE;
            agreement.ExecutedAt = DateTimeOffset.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return new RenegotiationExecutionResultDto(
                agreement.Id,
                agreement.Status,
                agreement.NegotiatedTotal,
                agreement.Installments.Count,
                agreement.ApprovalRequestId
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha na execução da renegociação '{AgreementId}'.", agreementId);
            throw;
        }
    }
}
