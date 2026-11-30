using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Credit.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Credit;

/// <summary>
/// Motor Principal de Credit Scoring Comportamental, Reservas Transacionais Anti-Overbooking e Avaliação de Limite.
/// </summary>
public class CustomerCreditEngineService
{
    private readonly AppDbContext _context;
    private readonly ILogger<CustomerCreditEngineService> _logger;

    public CustomerCreditEngineService(
        AppDbContext context,
        ILogger<CustomerCreditEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Recompõe a exposição em aberto e a exposição reservada a partir da fonte da verdade (Recebíveis + Reservas Ativas).
    /// Corrige eventuais drifts no cache do perfil do cliente.
    /// </summary>
    public async Task<(decimal CurrentExposure, decimal ReservedExposure)> RebuildExposureAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var nowServer = DateTimeOffset.UtcNow;

        // Expira reservas vencidas antes de calcular a exposição
        await ExpireStaleReservationsAsync(tenantId, customerId, cancellationToken);

        // 1. Recebíveis próprios em aberto (a vencer ou vencidos)
        var openReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.DeletedAt == null && r.Status.ToUpper() != "CANCELLED" && r.Status.ToUpper() != "CANCELED" && r.Status.ToUpper() != "PAID")
            .SumAsync(r => (decimal?)(r.Amount - r.PaidAmount), cancellationToken) ?? 0m;

        // 2. Reservas de crédito transacionais em status ACTIVE e válidas
        var activeReservations = await _context.CustomerCreditReservations
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == CreditReservationStatus.ACTIVE && r.ExpiresAt > nowServer)
            .SumAsync(r => (decimal?)r.ReservedAmount, cancellationToken) ?? 0m;

        // Atualiza os caches no perfil do cliente
        var profile = await GetOrCreateProfileAsync(tenantId, customerId, cancellationToken);
        profile.CachedCurrentExposure = openReceivables;
        profile.CachedReservedExposure = activeReservations;
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return (openReceivables, activeReservations);
    }

    /// <summary>
    /// Calcula o Credit Score Comportamental determinístico (0-1000 pts) e gera snapshot explicável.
    /// </summary>
    public async Task<CreditScoreCalculationResultDto> CalculateScoreAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetOrCreateProfileAsync(tenantId, customerId, cancellationToken);
        var receivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.DeletedAt == null && r.Status.ToUpper() != "CANCELLED" && r.Status.ToUpper() != "CANCELED")
            .ToListAsync(cancellationToken);

        int baseScore = 600;
        var positiveFactors = new List<string>();
        var negativeFactors = new List<string>();

        decimal totalAmount = receivables.Sum(r => r.Amount);
        decimal paidOnTime = receivables.Where(r => r.Status.ToUpper() == "PAID" && r.PaidDate.HasValue && r.PaidDate.Value <= r.DueDate).Sum(r => r.Amount);
        decimal onTimeRate = totalAmount > 0 ? (paidOnTime / totalAmount) : 1.0m;

        var overdueReceivables = receivables.Where(r => r.Status.ToUpper() != "PAID" && r.DueDate < DateOnly.FromDateTime(DateTime.UtcNow)).ToList();
        decimal overdueAmount = overdueReceivables.Sum(r => r.Amount - r.PaidAmount);

        decimal averageDelayDays = 0m;
        decimal maxDelayDays = 0m;

        if (receivables.Any(r => r.Status.ToUpper() == "PAID" && r.PaidDate.HasValue))
        {
            var delays = receivables
                .Where(r => r.Status.ToUpper() == "PAID" && r.PaidDate.HasValue)
                .Select(r => (r.PaidDate!.Value.ToDateTime(TimeOnly.MinValue) - r.DueDate.ToDateTime(TimeOnly.MinValue)).Days)
                .Where(d => d > 0)
                .ToList();

            if (delays.Any())
            {
                averageDelayDays = (decimal)delays.Average();
                maxDelayDays = delays.Max();
            }
        }

        // Ajustes de Score com base puramente financeira/comportamental
        if (onTimeRate >= 0.90m)
        {
            baseScore += 150;
            positiveFactors.Add($"Excelente pontualidade histórica ({onTimeRate * 100:F0}% dos pagamentos em dia)");
        }
        else if (onTimeRate < 0.70m)
        {
            baseScore -= 150;
            negativeFactors.Add($"Histórico de impontualidade (apenas {onTimeRate * 100:F0}% pagos no prazo)");
        }

        if (overdueAmount > 0)
        {
            baseScore -= 200;
            negativeFactors.Add($"Possui R$ {overdueAmount:N2} em títulos atualmente vencidos");
        }

        if (averageDelayDays > 15)
        {
            baseScore -= 100;
            negativeFactors.Add($"Atraso médio elevado de {averageDelayDays:F0} dias após o vencimento");
        }

        // Limita o Score entre 0 e 1000
        int finalScore = Math.Clamp(baseScore, 0, 1000);
        var riskClass = finalScore switch
        {
            >= 750 => CreditRiskClass.LOW,
            >= 550 => CreditRiskClass.MEDIUM,
            >= 350 => CreditRiskClass.HIGH,
            _ => CreditRiskClass.CRITICAL
        };

        const string modelVersion = "v1.0-FINANCIAL-DETERMINISTIC";

        // Registra o log explicável de scoring
        var scoreLog = new CustomerCreditScoreLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            CreditProfileId = profile.Id,
            PreviousScore = profile.Score,
            NewScore = finalScore,
            RiskClass = riskClass,
            ModelVersion = modelVersion,
            InputsSnapshotJson = JsonSerializer.Serialize(new { OnTimeRate = onTimeRate, AverageDelayDays = averageDelayDays, OverdueAmount = overdueAmount }),
            FactorsJson = JsonSerializer.Serialize(new { Positives = positiveFactors, Negatives = negativeFactors }),
            EvaluationReason = "Recálculo Comportamental Automático",
            EvaluatedAt = DateTimeOffset.UtcNow
        };

        profile.Score = finalScore;
        profile.RiskClass = riskClass;
        profile.ModelVersion = modelVersion;
        profile.LastEvaluatedAt = DateTimeOffset.UtcNow;

        _context.CustomerCreditScoreLogs.Add(scoreLog);
        await _context.SaveChangesAsync(cancellationToken);

        return new CreditScoreCalculationResultDto(
            finalScore,
            riskClass,
            modelVersion,
            onTimeRate,
            averageDelayDays,
            maxDelayDays,
            overdueAmount,
            profile.ApprovedCreditLimit > 0 ? (profile.CachedCurrentExposure / profile.ApprovedCreditLimit) * 100m : 0m,
            positiveFactors,
            negativeFactors
        );
    }

    /// <summary>
    /// Avalia a concessão de crédito para um pedido específico com ordenação determinística de regras.
    /// </summary>
    public async Task<CustomerCreditEvaluationResultDto> EvaluateCreditForOrderAsync(
        CustomerCreditEvaluationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetOrCreateProfileAsync(req.TenantId, req.CustomerId, cancellationToken);
        var (currentExp, reservedExp) = await RebuildExposureAsync(req.TenantId, req.CustomerId, cancellationToken);
        var policy = await ResolvePolicyAsync(req.TenantId, req.BranchId, cancellationToken);

        var reasonCodes = new List<CreditReasonCode>();

        // Filtro de Meio de Pagamento: Vendas à vista ou cartão adquirente NÃO consomem crédito
        bool isCreditMethod = req.PaymentMethodCode is "CARNE_PROPRIO" or "BOLETO_FATURADO" or "CREDIARIO_PROPRIO";
        decimal requestedCreditAmount = isCreditMethod ? req.RequestedCreditAmount : 0m;

        decimal approvedLimit = profile.ApprovedCreditLimit;
        decimal totalExposure = currentExp + reservedExp;
        decimal availableCredit = Math.Max(0m, approvedLimit - totalExposure);
        decimal projectedExposure = totalExposure + requestedCreditAmount;
        decimal excessAmount = Math.Max(0m, projectedExposure - approvedLimit);

        CreditDecision decision = CreditDecision.APPROVED;
        bool requiresApproval = false;

        // Regra 1: Perfil Bloqueado ou Suspenso
        if (profile.Status == CreditStatus.BLOCKED)
        {
            decision = CreditDecision.BLOCKED;
            reasonCodes.Add(CreditReasonCode.CREDIT_BLOCKED);
        }
        else if (profile.Status == CreditStatus.SUSPENDED)
        {
            decision = CreditDecision.BLOCKED;
            reasonCodes.Add(CreditReasonCode.CREDIT_SUSPENDED);
        }

        // Regra 2: Inadimplência Crítica pela Política
        var overdueReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == req.TenantId && r.CustomerId == req.CustomerId && r.DeletedAt == null && r.Status.ToUpper() != "CANCELLED" && r.Status.ToUpper() != "CANCELED" && r.Status.ToUpper() != "PAID" && r.DueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        if (overdueReceivables.Any())
        {
            int maxDaysOverdue = overdueReceivables.Max(r => (DateTime.UtcNow.Date - r.DueDate.ToDateTime(TimeOnly.MinValue)).Days);
            if (maxDaysOverdue > policy.MaxOverdueDaysBeforeBlock)
            {
                decision = CreditDecision.REQUIRES_APPROVAL;
                reasonCodes.Add(CreditReasonCode.CRITICAL_OVERDUE);
                requiresApproval = true;
            }
        }

        // Regra 3: Score Abaixo do Mínimo
        if (profile.Score < policy.ManualReviewScoreThreshold)
        {
            decision = CreditDecision.MANUAL_REVIEW;
            reasonCodes.Add(CreditReasonCode.LOW_SCORE);
            requiresApproval = true;
        }

        // Regra 4: Limite Insuficiente
        if (isCreditMethod && excessAmount > 0m)
        {
            decision = CreditDecision.REQUIRES_APPROVAL;
            reasonCodes.Add(CreditReasonCode.LIMIT_EXCEEDED);
            requiresApproval = true;
        }

        // A blocked profile is a hard denial, never an approval override.
        if (profile.Status == CreditStatus.BLOCKED || profile.Status == CreditStatus.SUSPENDED)
        {
            decision = CreditDecision.BLOCKED;
            requiresApproval = false;
        }

        if (decision == CreditDecision.APPROVED && isCreditMethod)
        {
            reasonCodes.Add(CreditReasonCode.AVAILABLE_CREDIT_SUFFICIENT);
        }

        return new CustomerCreditEvaluationResultDto(
            decision,
            reasonCodes,
            approvedLimit,
            currentExp,
            reservedExp,
            availableCredit,
            requestedCreditAmount,
            projectedExposure,
            excessAmount,
            profile.Score,
            profile.RiskClass,
            policy.PolicyVersion,
            requiresApproval
        );
    }

    /// <summary>
    /// Cria uma reserva transacional de crédito (Anti-Overbooking no PDV) com idmepotência estrita.
    /// </summary>
    public async Task<CreditReservationResultDto> CreateReservationAsync(
        CreditReservationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        if (req.Amount <= 0 || req.ExpirationMinutes < 1 || req.ExpirationMinutes > 60 || string.IsNullOrWhiteSpace(req.IdempotencyKey) || string.IsNullOrWhiteSpace(req.SaleDraftId))
            throw new InvalidOperationException("Invalid credit reservation.");

        // PostgreSQL serializable transaction prevents concurrent overbooking. A serialization
        // conflict aborts the operation; the caller may retry with the same idempotency key.
        await using var transaction = _context.Database.IsRelational() && _context.Database.CurrentTransaction == null
            ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;

        // 1. Verificação de Idempotência
        var existing = await _context.CustomerCreditReservations
            .FirstOrDefaultAsync(r => r.TenantId == req.TenantId && r.IdempotencyKey == req.IdempotencyKey, cancellationToken);

        if (existing != null)
        {
            if (existing.ReservedAmount != req.Amount || existing.CustomerId != req.CustomerId || existing.BranchId != req.BranchId || existing.SaleDraftId != req.SaleDraftId)
            {
                throw new InvalidOperationException("IdempotencyKey conflict: reservation does not match this request.");
            }

            return new CreditReservationResultDto(
                existing.Id,
                existing.CustomerId,
                existing.ReservedAmount,
                existing.Status,
                existing.ReservedAt,
                existing.ExpiresAt,
                IsReusedExisting: true
            );
        }

        // 2. Transação e Reavaliação de Limite Sob Locking
        var profile = await GetOrCreateProfileAsync(req.TenantId, req.CustomerId, cancellationToken);
        var (currentExp, reservedExp) = await RebuildExposureAsync(req.TenantId, req.CustomerId, cancellationToken);
        if (profile.Status == CreditStatus.BLOCKED || profile.Status == CreditStatus.SUSPENDED)
            throw new InvalidOperationException("Credit profile blocked or suspended.");
        decimal available = Math.Max(0m, profile.ApprovedCreditLimit - (currentExp + reservedExp));

        if (req.Amount > available)
        {
            throw new InvalidOperationException($"Insufficient credit available to create reservation. Available: {available:N2}, Requested: {req.Amount:N2}.");
        }

        var nowServer = DateTimeOffset.UtcNow;
        var reservation = new CustomerCreditReservation
        {
            Id = Guid.NewGuid(),
            TenantId = req.TenantId,
            CustomerId = req.CustomerId,
            BranchId = req.BranchId,
            CreditProfileId = profile.Id,
            SaleDraftId = req.SaleDraftId,
            IdempotencyKey = req.IdempotencyKey,
            ReservedAmount = req.Amount,
            Status = CreditReservationStatus.ACTIVE,
            ReservedAt = nowServer,
            ExpiresAt = nowServer.AddMinutes(req.ExpirationMinutes),
            Version = Guid.NewGuid().ToByteArray()
        };

        _context.CustomerCreditReservations.Add(reservation);

        // Atualiza a exposição reservada no cache
        profile.CachedReservedExposure += req.Amount;
        await _context.SaveChangesAsync(cancellationToken);
        if (transaction != null) await transaction.CommitAsync(cancellationToken);

        return new CreditReservationResultDto(
            reservation.Id,
            reservation.CustomerId,
            reservation.ReservedAmount,
            reservation.Status,
            reservation.ReservedAt,
            reservation.ExpiresAt,
            IsReusedExisting: false
        );
    }

    /// <summary>
    /// Converte a reserva em venda faturada sem gerar dupla exposição contra o recebível.
    /// </summary>
    public async Task ConvertReservationAsync(
        Guid tenantId,
        Guid reservationId,
        Guid receivableId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = _context.Database.IsRelational() && _context.Database.CurrentTransaction == null
            ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;
        var reservation = await _context.CustomerCreditReservations
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == reservationId, cancellationToken);

        if (reservation == null)
            throw new InvalidOperationException($"Reservation '{reservationId}' not found.");

        if (reservation.Status == CreditReservationStatus.CONVERTED)
        {
            if (reservation.ConvertedReceivableId != receivableId)
                throw new InvalidOperationException("Reservation already converted to another receivable.");
            return;
        }
        if (reservation.ExpiresAt <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException("Cannot convert expired reservation.");

        if (reservation.Status != CreditReservationStatus.ACTIVE)
            throw new InvalidOperationException($"Cannot convert reservation in status '{reservation.Status}'.");

        var receivable = await _context.FinancialReceivables.AsNoTracking()
            .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.Id == receivableId
                && r.CustomerId == reservation.CustomerId && r.DeletedAt == null, cancellationToken);
        if (receivable == null || (reservation.BranchId.HasValue && receivable.BranchId != reservation.BranchId.Value)
            || receivable.Status.ToUpperInvariant() is "CANCELED" or "CANCELLED" or "PAID"
            || receivable.Amount != reservation.ReservedAmount || receivable.PaidAmount != 0m)
            throw new InvalidOperationException("Receivable does not match the active credit reservation.");

        reservation.Status = CreditReservationStatus.CONVERTED;
        reservation.ConvertedAt = DateTimeOffset.UtcNow;
        reservation.ConvertedReceivableId = receivableId;

        await _context.SaveChangesAsync(cancellationToken);

        // Recompõe exposição sem dupla contagem
        await RebuildExposureAsync(tenantId, reservation.CustomerId, cancellationToken);
        if (transaction != null) await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Libera uma reserva em caso de cancelamento do carrinho/PDV.
    /// </summary>
    public async Task ReleaseReservationAsync(
        Guid tenantId,
        Guid reservationId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _context.CustomerCreditReservations
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == reservationId, cancellationToken);

        if (reservation == null || reservation.Status != CreditReservationStatus.ACTIVE)
            return;

        reservation.Status = CreditReservationStatus.RELEASED;
        reservation.ReleasedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        await RebuildExposureAsync(tenantId, reservation.CustomerId, cancellationToken);
    }

    /// <summary>
    /// Rotina de expiração automática para reservas ativas que ultrapassaram o timestamp do servidor (ExpiresAt).
    /// </summary>
    public async Task<int> ExpireStaleReservationsAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var nowServer = DateTimeOffset.UtcNow;
        var staleReservations = await _context.CustomerCreditReservations
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == CreditReservationStatus.ACTIVE && r.ExpiresAt <= nowServer)
            .ToListAsync(cancellationToken);

        if (!staleReservations.Any()) return 0;

        foreach (var res in staleReservations)
        {
            res.Status = CreditReservationStatus.EXPIRED;
            res.ReleasedAt = nowServer;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return staleReservations.Count;
    }

    private async Task<CustomerCreditProfile> GetOrCreateProfileAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken)
    {
        var profile = await _context.CustomerCreditProfiles
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);

        if (profile == null)
        {
            profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 0m, // Credit requires an explicit authorized grant.
                Score = 600,
                ModelVersion = "v1.0",
                RiskClass = CreditRiskClass.MEDIUM,
                Status = CreditStatus.ACTIVE,
                Version = Guid.NewGuid().ToByteArray()
            };

            _context.CustomerCreditProfiles.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return profile;
    }

    private async Task<CustomerCreditPolicy> ResolvePolicyAsync(Guid tenantId, Guid? branchId, CancellationToken cancellationToken)
    {
        var policies = await _context.CustomerCreditPolicies
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .OrderBy(p => p.PriorityOrder)
            .ToListAsync(cancellationToken);

        if (branchId.HasValue)
        {
            var branchPolicy = policies.FirstOrDefault(p => p.BranchId == branchId.Value);
            if (branchPolicy != null) return branchPolicy;
        }

        return policies.FirstOrDefault(p => p.BranchId == null) ?? new CustomerCreditPolicy
        {
            TenantId = tenantId,
            PolicyVersion = "1.0-DEFAULT",
            MaxOverdueDaysBeforeBlock = 15,
            ManualReviewScoreThreshold = 400
        };
    }
}
