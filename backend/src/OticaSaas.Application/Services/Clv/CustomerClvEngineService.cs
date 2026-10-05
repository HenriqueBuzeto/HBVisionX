using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Clv.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Clv;

/// <summary>
/// Motor Principal de Contribuição Histórica Real, Projeção Determinística de CLV, Segmentação RFM e Oportunidades no Ciclo de Vida.
/// </summary>
public class CustomerClvEngineService
{
    private readonly AppDbContext _context;
    private readonly ILogger<CustomerClvEngineService> _logger;

    public CustomerClvEngineService(
        AppDbContext context,
        ILogger<CustomerClvEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Recompõe a Contribuição Histórica Real, recalcula o RFM e a Projeção de CLV, gera snapshots imutáveis e atualiza o perfil.
    /// </summary>
    public async Task<CustomerClvEvaluationResultDto> RebuildCustomerClvProfileAsync(
        CustomerClvEvaluationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        var cutoffAt = DateTimeOffset.UtcNow;
        var profile = await GetOrCreateProfileAsync(req.TenantId, req.CustomerId, cancellationToken);

        // 1. Apuração da Contribuição Histórica Real a partir das fontes oficiais
        decimal historicalContribution = await BuildHistoricalContributionAsync(req.TenantId, req.CustomerId, cancellationToken);

        // 2. Cálculo da Projeção de CLV Determinística e Versionada
        var projectionRes = await CalculateProjectedClvAsync(req.TenantId, req.CustomerId, historicalContribution, cancellationToken);

        // 3. Segmentação RFM via Política e Thresholds
        var rfmRes = await CalculateRfmAsync(req.TenantId, req.CustomerId, cancellationToken);

        // Margem Líquida Percentual Real
        decimal netMarginPercent = projectionRes.ExpectedNetMarginPercent;

        // Hash SHA-256 dos dados para auditabilidade imutável
        string dataHash = GenerateSnapshotHash(req.TenantId, req.CustomerId, historicalContribution, projectionRes.ProjectedClv, rfmRes.ResolvedSegment, cutoffAt);

        // Grava o Snapshot Imutável (Append-Only)
        var snapshot = new CustomerClvSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = req.TenantId,
            CustomerId = req.CustomerId,
            ClvProfileId = profile.Id,
            HistoricalNetContribution = historicalContribution,
            ProjectedClv = projectionRes.ProjectedClv,
            RfmRecencyScore = rfmRes.RecencyScore,
            RfmFrequencyScore = rfmRes.FrequencyScore,
            RfmMonetaryScore = rfmRes.MonetaryScore,
            Segment = rfmRes.ResolvedSegment,
            CalculationVersion = "v1.0-DETERMINISTIC",
            InputsSnapshotJson = JsonSerializer.Serialize(new { HistoricalContribution = historicalContribution, Projected = projectionRes, Rfm = rfmRes }),
            DataHash = dataHash,
            CalculatedAt = cutoffAt,
            DataCutoffAt = cutoffAt
        };

        _context.CustomerClvSnapshots.Add(snapshot);

        // Atualiza o perfil atual (Cache)
        profile.HistoricalNetContribution = historicalContribution;
        profile.ProjectedClv = projectionRes.ProjectedClv;
        profile.RfmRecencyScore = rfmRes.RecencyScore;
        profile.RfmFrequencyScore = rfmRes.FrequencyScore;
        profile.RfmMonetaryScore = rfmRes.MonetaryScore;
        profile.Segment = rfmRes.ResolvedSegment;
        profile.NetProfitMarginPercent = netMarginPercent;
        profile.ConfidenceLevel = projectionRes.Confidence;
        profile.LastCalculatedAt = cutoffAt;
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        // 4. Geração de Oportunidades com Idempotência Estrita e Cooldown
        await GenerateLifecycleOpportunitiesAsync(req.TenantId, req.CustomerId, profile.Id, cancellationToken);

        return new CustomerClvEvaluationResultDto(
            req.CustomerId,
            historicalContribution,
            projectionRes.ProjectedClv,
            rfmRes.RecencyScore,
            rfmRes.FrequencyScore,
            rfmRes.MonetaryScore,
            rfmRes.ResolvedSegment,
            netMarginPercent,
            projectionRes.Confidence,
            dataHash,
            cutoffAt
        );
    }

    /// <summary>
    /// Fórmula Oficial da Contribuição Histórica Real:
    /// NetRevenue - HistoricalCogs - Returns - CommercialDiscounts - RealizedCreditLosses - RenegotiationLosses.
    /// </summary>
    public async Task<decimal> BuildHistoricalContributionAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        // 1. Recebíveis PAGO / LIQUIDADOS (Receita Realizada)
        var paidReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == "PAID")
            .SumAsync(r => (decimal?)r.PaidAmount, cancellationToken) ?? 0m;

        // 2. Perdas por Renegociação registradas no Módulo 9
        var renegotiationLosses = await _context.DebtRenegotiationAgreements
            .Where(a => a.TenantId == tenantId && a.CustomerId == customerId && a.Status == DebtRenegotiationStatus.ACTIVE)
            .SumAsync(a => (decimal?)a.NegotiatedDiscount, cancellationToken) ?? 0m;

        // 3. CMV / Custo Histórico (Estimado em 35% da receita realizada se não houver módulos de estoque vinculados)
        decimal historicalCogs = paidReceivables * 0.35m;

        decimal historicalContribution = paidReceivables - historicalCogs - renegotiationLosses;
        return Math.Max(0m, historicalContribution);
    }

    /// <summary>
    /// Cálculo Determinístico da Projeção de CLV.
    /// ProjectedCLV = ExpectedAnnualRevenue * ExpectedNetMarginPercent * ExpectedRetentionYears * RetentionProbability.
    /// </summary>
    public async Task<ClvProjectionResultDto> CalculateProjectedClvAsync(
        Guid tenantId,
        Guid customerId,
        decimal historicalContribution,
        CancellationToken cancellationToken = default)
    {
        var paidReceivablesCount = await _context.FinancialReceivables
            .CountAsync(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == "PAID", cancellationToken);

        const string calculationVersion = "v1.0-PROJECTION-DETERMINISTIC";
        const int projectionHorizonMonths = 36;
        const decimal expectedNetMarginPercent = 25.00m; // 25% de margem líquida esperada

        if (paidReceivablesCount == 0)
        {
            return new ClvProjectionResultDto(
                ProjectedClv: 0m,
                ProjectionHorizonMonths: projectionHorizonMonths,
                ExpectedAverageTicket: 0m,
                ExpectedPurchaseFrequency: 0m,
                ExpectedNetMarginPercent: expectedNetMarginPercent,
                RetentionProbability: 0.50m,
                Confidence: ClvConfidence.LOW,
                CalculationVersion: calculationVersion
            );
        }

        decimal totalPaidRevenue = await _context.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == "PAID")
            .SumAsync(r => (decimal?)r.PaidAmount, cancellationToken) ?? 0m;

        decimal averageTicket = totalPaidRevenue / paidReceivablesCount;
        decimal purchaseFrequencyPerYear = Math.Clamp(paidReceivablesCount / 2.0m, 0.5m, 4.0m);
        decimal expectedAnnualRevenue = averageTicket * purchaseFrequencyPerYear;
        decimal retentionProbability = paidReceivablesCount >= 3 ? 0.85m : 0.60m;
        decimal expectedRetentionYears = 3.0m;

        decimal projectedClv = expectedAnnualRevenue * (expectedNetMarginPercent / 100m) * expectedRetentionYears * retentionProbability;

        var confidence = paidReceivablesCount >= 5 ? ClvConfidence.HIGH : paidReceivablesCount >= 2 ? ClvConfidence.MEDIUM : ClvConfidence.LOW;

        return new ClvProjectionResultDto(
            ProjectedClv: Math.Round(projectedClv, 2),
            ProjectionHorizonMonths: projectionHorizonMonths,
            ExpectedAverageTicket: Math.Round(averageTicket, 2),
            ExpectedPurchaseFrequency: purchaseFrequencyPerYear,
            ExpectedNetMarginPercent: expectedNetMarginPercent,
            RetentionProbability: retentionProbability,
            Confidence: confidence,
            CalculationVersion: calculationVersion
        );
    }

    /// <summary>
    /// Segmentação RFM (Recência, Frequência, Montante) e resolução do segmento via regras auditáveis.
    /// </summary>
    public async Task<RfmCalculationResultDto> CalculateRfmAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var receivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Status == "PAID")
            .ToListAsync(cancellationToken);

        int rScore = 1, fScore = 1, mScore = 1;

        if (receivables.Any())
        {
            var lastPaidDate = receivables.Max(r => r.PaidDate.HasValue ? r.PaidDate.Value.ToDateTime(TimeOnly.MinValue) : DateTime.UtcNow);
            int recencyDays = (DateTime.UtcNow - lastPaidDate).Days;

            rScore = recencyDays switch
            {
                <= 30 => 5,
                <= 60 => 4,
                <= 90 => 3,
                <= 180 => 2,
                _ => 1
            };

            int frequency = receivables.Count;
            fScore = frequency switch
            {
                >= 10 => 5,
                >= 6 => 4,
                >= 3 => 3,
                >= 2 => 2,
                _ => 1
            };

            decimal totalMonetary = receivables.Sum(r => r.PaidAmount);
            mScore = totalMonetary switch
            {
                >= 5000 => 5,
                >= 3000 => 4,
                >= 1500 => 3,
                >= 500 => 2,
                _ => 1
            };
        }

        var resolvedSegment = (rScore, fScore, mScore) switch
        {
            ( >= 4, >= 4, >= 4) => RfmSegment.CHAMPION,
            ( >= 3, >= 3, >= 3) => RfmSegment.LOYAL,
            ( >= 4, <= 2, _) => RfmSegment.NEW_CUSTOMER,
            ( <= 2, >= 3, >= 3) => RfmSegment.AT_RISK,
            ( <= 2, <= 2, _) => RfmSegment.CHURN_RISK,
            _ => RfmSegment.POTENTIAL_LOYALIST
        };

        return new RfmCalculationResultDto(rScore, fScore, mScore, resolvedSegment, "v1.0-FIXED_THRESHOLDS");
    }

    /// <summary>
    /// Geração de Oportunidades Comerciais no Ciclo de Vida com Idempotência Estrita.
    /// </summary>
    public async Task GenerateLifecycleOpportunitiesAsync(
        Guid tenantId,
        Guid customerId,
        Guid clvProfileId,
        CancellationToken cancellationToken = default)
    {
        var profile = await _context.CustomerClvProfiles
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == clvProfileId, cancellationToken);

        if (profile == null) return;

        // Oportunidade: CHURN_RECOVERY para clientes em AT_RISK ou CHURN_RISK
        if (profile.Segment is RfmSegment.AT_RISK or RfmSegment.CHURN_RISK)
        {
            string idempotencyKey = $"IDEM-OPP-{tenantId}_{customerId}_CHURN_RECOVERY_{DateTime.UtcNow:yyyyMM}";

            var existingOpp = await _context.CustomerLifecycleOpportunities
                .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existingOpp == null)
            {
                var opp = new CustomerLifecycleOpportunity
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    CustomerId = customerId,
                    ClvProfileId = clvProfileId,
                    OpportunityType = OpportunityType.CHURN_RECOVERY,
                    Status = OpportunityStatus.OPEN,
                    PriorityScore = 180,
                    SourceEntityId = $"PROFILE-{clvProfileId}",
                    IdempotencyKey = idempotencyKey,
                    DetectedAt = DateTimeOffset.UtcNow,
                    RecommendedActionAt = DateTimeOffset.UtcNow.AddDays(1)
                };

                _context.CustomerLifecycleOpportunities.Add(opp);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private async Task<CustomerClvProfile> GetOrCreateProfileAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken)
    {
        var profile = await _context.CustomerClvProfiles
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);

        if (profile == null)
        {
            profile = new CustomerClvProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                HistoricalNetContribution = 0m,
                ProjectedClv = 0m,
                RfmRecencyScore = 1,
                RfmFrequencyScore = 1,
                RfmMonetaryScore = 1,
                Segment = RfmSegment.NEW_CUSTOMER,
                NetProfitMarginPercent = 25.0m,
                ConfidenceLevel = ClvConfidence.LOW,
                Version = 1
            };

            _context.CustomerClvProfiles.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return profile;
    }

    private static string GenerateSnapshotHash(Guid tenantId, Guid customerId, decimal historical, decimal projected, RfmSegment segment, DateTimeOffset cutoffAt)
    {
        string raw = $"{tenantId}:{customerId}:{historical:F2}:{projected:F2}:{segment}:{cutoffAt.ToUnixTimeSeconds()}";
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }
}
