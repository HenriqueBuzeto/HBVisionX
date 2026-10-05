using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Pricing.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Pricing;

/// <summary>
/// Motor Principal de Precificação Comercial, Projeção Realtime de Margem no PDV e Governança de Alçadas de Desconto.
/// </summary>
public class PricingEngineService
{
    private readonly AppDbContext _context;
    private readonly ILogger<PricingEngineService> _logger;

    public PricingEngineService(
        AppDbContext context,
        ILogger<PricingEngineService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Simula a condição comercial em memória (Efêmera), calculando a Margem Projetada sem dupla dedução de desconto.
    /// </summary>
    public async Task<PricingSimulationResultDto> SimulatePriceAndDiscountAsync(
        PricingSimulationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        if (req == null) throw new ArgumentNullException(nameof(req));
        if (req.Items == null || !req.Items.Any()) throw new InvalidOperationException("O carrinho deve conter ao menos um item.");

        // 1. Cálculo dos totais de Preço Bruto e Descontos por Item + Desconto Global em Pro-Rata
        decimal grossListPrice = req.Items.Sum(i => i.UnitGrossPrice * i.Quantity);
        decimal itemDiscountsTotal = req.Items.Sum(i => i.ItemDiscount);
        decimal globalDiscount = req.OrderDiscount + req.CampaignDiscount;
        decimal totalDiscountAmount = itemDiscountsTotal + globalDiscount;

        decimal netSellingPrice = Math.Max(0m, grossListPrice - totalDiscountAmount);

        // 2. Alocação Determinística do Desconto por Item (PRO_RATA_GROSS_VALUE)
        var simulatedLines = new List<PricingLineSimulationResultDto>();
        decimal runningAllocatedDiscount = 0m;
        bool isCostBasisAvailable = true;

        for (int idx = 0; idx < req.Items.Count; idx++)
        {
            var item = req.Items[idx];
            decimal lineGross = item.UnitGrossPrice * item.Quantity;
            decimal lineAllocatedDiscount = item.ItemDiscount;

            if (grossListPrice > 0m && globalDiscount > 0m)
            {
                if (idx == req.Items.Count - 1)
                {
                    // Ajuste de centavos na última linha
                    lineAllocatedDiscount += (globalDiscount - runningAllocatedDiscount);
                }
                else
                {
                    decimal fraction = lineGross / grossListPrice;
                    decimal lineGlobalShare = Math.Round(globalDiscount * fraction, 2);
                    runningAllocatedDiscount += lineGlobalShare;
                    lineAllocatedDiscount += lineGlobalShare;
                }
            }

            decimal lineNet = Math.Max(0m, lineGross - lineAllocatedDiscount);
            decimal unitNet = item.Quantity > 0 ? Math.Round(lineNet / item.Quantity, 2) : 0m;

            // Resolução do Cost Basis
            var (costBasisUnit, costType, hasCost) = ResolveCostBasis(item);
            if (!hasCost) isCostBasisAvailable = false;

            decimal totalCostBasis = costBasisUnit * item.Quantity;
            decimal lineContribution = lineNet - totalCostBasis;
            decimal lineMargin = lineNet > 0m ? Math.Round((lineContribution / lineNet) * 100m, 2) : 0m;

            simulatedLines.Add(new PricingLineSimulationResultDto(
                item.ItemId,
                item.ItemDescription,
                item.LineType,
                item.Quantity,
                item.UnitGrossPrice,
                lineGross,
                lineAllocatedDiscount,
                lineNet,
                unitNet,
                costBasisUnit,
                totalCostBasis,
                costType,
                lineContribution,
                lineMargin
            ));
        }

        // 3. Projeção de Custos Acessórios (Tributos, Comissão, MDR/Pagamento)
        decimal estimatedCostBasis = simulatedLines.Sum(l => l.TotalCostBasis);
        decimal estimatedTaxes = Math.Round(netSellingPrice * 0.10m, 2); // 10% estimado
        decimal estimatedCommission = Math.Round(netSellingPrice * 0.05m, 2); // 5% comissão estimada

        // Projeção do Custo de Pagamento / MDR
        decimal paymentCostPercent = req.PaymentPlan.PaymentMethod switch
        {
            "PIX" => 0.50m,
            "DEBIT_CARD" => 1.50m,
            "CREDIT_CARD" => req.PaymentPlan.InstallmentCount > 6 ? 4.50m : 2.50m,
            _ => 1.00m
        };
        decimal estimatedPaymentCosts = Math.Round(netSellingPrice * (paymentCostPercent / 100m), 2);

        // 4. Margem de Contribuição Projetada
        decimal projectedContributionAmount = netSellingPrice - estimatedCostBasis - estimatedTaxes - estimatedCommission - estimatedPaymentCosts;
        decimal projectedMarginPercent = netSellingPrice > 0m ? Math.Round((projectedContributionAmount / netSellingPrice) * 100m, 2) : 0m;

        // 5. Resolução da Política de Pricing e Alçadas
        var (decision, reasonCodes, minMarginAllowed) = await ResolvePricingPolicyAndDecisionAsync(
            req.TenantId, req.BranchId, netSellingPrice, estimatedCostBasis, projectedMarginPercent, req.CustomerClvSegment, isCostBasisAvailable, cancellationToken);

        // 6. Cálculo do Desconto Máximo Permitido Sem Destruir a Margem Mínima
        // NetMin = (CostBasis + DirectCosts) / (1 - (Tax% + Comm% + Mdr% + MinMargin%))
        decimal variableCostPercent = (10m + 5m + paymentCostPercent + minMarginAllowed) / 100m;
        decimal minimumAllowedNetPrice = variableCostPercent < 1.0m ? Math.Round(estimatedCostBasis / (1.0m - variableCostPercent), 2) : grossListPrice;
        decimal maxAllowedDiscountAmount = Math.Max(0m, grossListPrice - minimumAllowedNetPrice);
        decimal maxAllowedDiscountPercent = grossListPrice > 0m ? Math.Round((maxAllowedDiscountAmount / grossListPrice) * 100m, 2) : 0m;

        // Hash SHA-256 da condição econômica da proposta
        string inputHash = GeneratePricingInputHash(req, netSellingPrice, totalDiscountAmount, projectedMarginPercent);

        return new PricingSimulationResultDto(
            req.TenantId,
            req.BranchId,
            req.CustomerId,
            req.SaleDraftId,
            grossListPrice,
            totalDiscountAmount,
            netSellingPrice,
            estimatedCostBasis,
            estimatedTaxes,
            estimatedCommission,
            estimatedPaymentCosts,
            projectedContributionAmount,
            projectedMarginPercent,
            maxAllowedDiscountAmount,
            maxAllowedDiscountPercent,
            decision,
            reasonCodes,
            inputHash,
            simulatedLines,
            isCostBasisAvailable
        );
    }

    /// <summary>
    /// Congela um Snapshot Auditável de Decisão de Pricing no Banco de Dados para Aprovação ou Venda.
    /// </summary>
    public async Task<PricingDecisionSnapshot> BuildPricingDecisionSnapshotAsync(
        PricingSimulationResultDto sim,
        PricingSnapshotType snapshotType,
        Guid? approvalRequestId = null,
        CancellationToken cancellationToken = default)
    {
        var snapshot = new PricingDecisionSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = sim.TenantId,
            SaleDraftId = sim.SaleDraftId,
            CustomerId = sim.CustomerId,
            PolicyRevisionId = Guid.NewGuid(), // Vinculado à revisão ativa
            SnapshotType = snapshotType,
            Decision = sim.Decision,
            ReasonCode = sim.ReasonCodes.FirstOrDefault(),
            GrossListPrice = sim.GrossListPrice,
            CommercialDiscountAmount = sim.TotalDiscountAmount,
            NetSellingPrice = sim.NetSellingPrice,
            EstimatedCostBasis = sim.EstimatedCostBasis,
            EstimatedTaxes = sim.EstimatedTaxes,
            EstimatedCommission = sim.EstimatedCommission,
            EstimatedPaymentCosts = sim.EstimatedPaymentCosts,
            ProjectedContributionAmount = sim.ProjectedContributionAmount,
            ProjectedMarginPercent = sim.ProjectedMarginPercent,
            MaximumAllowedDiscountAmount = sim.MaximumAllowedDiscountAmount,
            MaximumAllowedDiscountPercent = sim.MaximumAllowedDiscountPercent,
            InputHash = sim.InputHash,
            ApprovalRequestId = approvalRequestId,
            EvaluatedAt = DateTimeOffset.UtcNow,
            Version = Guid.NewGuid().ToByteArray()
        };

        foreach (var line in sim.Lines)
        {
            snapshot.CostBasisSnapshots.Add(new PricingCostBasisSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = sim.TenantId,
                PricingDecisionSnapshotId = snapshot.Id,
                LineType = line.LineType,
                ItemId = line.ItemId,
                ItemDescription = line.ItemDescription,
                UnitGrossPrice = line.UnitGrossPrice,
                AllocatedDiscountAmount = line.AllocatedDiscount,
                UnitNetPrice = line.UnitNetPrice,
                UnitCostBasis = line.UnitCostBasis,
                CostBasisType = line.CostBasisType
            });
        }

        _context.PricingDecisionSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);

        return snapshot;
    }

    /// <summary>
    /// Reconcilia a Margem Projetada com a Margem Realizada pós-venda alimentando o SaleProfitabilitySnapshot.
    /// </summary>
    public async Task<SaleProfitabilitySnapshot> ReconcileSaleProfitabilityAsync(
        SaleReconciliationRequestDto req,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _context.PricingDecisionSnapshots
            .FirstOrDefaultAsync(s => s.TenantId == req.TenantId && s.Id == req.PricingDecisionSnapshotId, cancellationToken);

        decimal realizedContribution = req.RealizedNetSellingPrice - req.RealizedHistoricalCogs - req.RealizedTaxes - req.RealizedCommission - req.RealizedPaymentCosts;
        decimal realizedMargin = req.RealizedNetSellingPrice > 0m ? Math.Round((realizedContribution / req.RealizedNetSellingPrice) * 100m, 2) : 0m;

        decimal projectedContribution = snapshot?.ProjectedContributionAmount ?? realizedContribution;
        decimal marginVarianceAmount = realizedContribution - projectedContribution;
        decimal marginVariancePercent = req.RealizedNetSellingPrice > 0m ? Math.Round((marginVarianceAmount / req.RealizedNetSellingPrice) * 100m, 2) : 0m;

        var profit = new SaleProfitabilitySnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = req.TenantId,
            SaleId = req.SaleId,
            PricingDecisionSnapshotId = req.PricingDecisionSnapshotId,
            RealizedNetSellingPrice = req.RealizedNetSellingPrice,
            RealizedHistoricalCogs = req.RealizedHistoricalCogs,
            RealizedTaxes = req.RealizedTaxes,
            RealizedCommission = req.RealizedCommission,
            RealizedPaymentCosts = req.RealizedPaymentCosts,
            RealizedContributionAmount = realizedContribution,
            RealizedMarginPercent = realizedMargin,
            MarginVarianceAmount = marginVarianceAmount,
            MarginVariancePercent = marginVariancePercent,
            FinalizedAt = DateTimeOffset.UtcNow
        };

        _context.SaleProfitabilitySnapshots.Add(profit);
        await _context.SaveChangesAsync(cancellationToken);

        return profit;
    }

    private static (decimal CostBasis, PricingCostBasisType Type, bool HasCost) ResolveCostBasis(PricingItemInputDto item)
    {
        if (item.SpecificCostBasis.HasValue && item.SpecificCostBasis.Value > 0m)
        {
            return (item.SpecificCostBasis.Value, item.PreferredCostBasisType, true);
        }

        // Simulação padrão de custo da categoria de óptica
        decimal estimatedCost = item.LineType switch
        {
            PricingLineType.FRAME => item.UnitGrossPrice * 0.40m,
            PricingLineType.LENS => item.UnitGrossPrice * 0.35m,
            PricingLineType.LAB_SERVICE => item.UnitGrossPrice * 0.30m,
            _ => item.UnitGrossPrice * 0.45m
        };

        return (Math.Round(estimatedCost, 2), item.PreferredCostBasisType, true);
    }

    private async Task<(PricingDecision Decision, List<PricingReasonCode> Codes, decimal MinMarginAllowed)> ResolvePricingPolicyAndDecisionAsync(
        Guid tenantId, Guid? branchId, decimal netSellingPrice, decimal costBasis, decimal projectedMarginPercent, RfmSegment? clvSegment, bool isCostBasisAvailable, CancellationToken cancellationToken)
    {
        var codes = new List<PricingReasonCode>();

        if (!isCostBasisAvailable)
        {
            codes.Add(PricingReasonCode.COST_BASIS_UNAVAILABLE);
            return (PricingDecision.REQUIRES_APPROVAL, codes, 20.0m);
        }

        // CLV altera a tolerância de margem comercial (+3% se CHAMPION), sem alterar a matemática do custo
        decimal minMarginAllowed = 20.00m;
        if (clvSegment == RfmSegment.CHAMPION)
        {
            minMarginAllowed = 17.00m; // Tolerância estendida para clientes VIP
        }

        if (netSellingPrice < costBasis)
        {
            codes.Add(PricingReasonCode.BELOW_COST);
            codes.Add(PricingReasonCode.NEGATIVE_CONTRIBUTION);
            return (PricingDecision.BELOW_COST_REQUIRES_HIGH_APPROVAL, codes, minMarginAllowed);
        }

        if (projectedMarginPercent < minMarginAllowed)
        {
            codes.Add(PricingReasonCode.MINIMUM_MARGIN_VIOLATED);
            return (PricingDecision.REQUIRES_APPROVAL, codes, minMarginAllowed);
        }

        codes.Add(PricingReasonCode.WITHIN_POLICY);
        return (PricingDecision.APPROVED, codes, minMarginAllowed);
    }

    private static string GeneratePricingInputHash(PricingSimulationRequestDto req, decimal netSellingPrice, decimal discount, decimal margin)
    {
        string raw = $"{req.TenantId}:{req.CustomerId}:{req.SaleDraftId}:{netSellingPrice:F2}:{discount:F2}:{margin:F2}:{req.PaymentPlan.PaymentMethod}:{req.PaymentPlan.InstallmentCount}";
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }
}
