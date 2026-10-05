using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Pricing.Dtos;

public record PricingItemInputDto(
    string ItemId,
    string ItemDescription,
    PricingLineType LineType,
    decimal UnitGrossPrice,
    int Quantity,
    decimal ItemDiscount,
    decimal? SpecificCostBasis,
    PricingCostBasisType PreferredCostBasisType = PricingCostBasisType.LAST_ACQUISITION_COST
);

public record PricingPaymentPlanInputDto(
    string PaymentMethod, // "PIX", "CREDIT_CARD", "DEBIT_CARD", "STORE_CREDIT"
    int InstallmentCount = 1,
    string? Acquirer = null
);

public record PricingSimulationRequestDto(
    Guid TenantId,
    Guid? BranchId,
    Guid CustomerId,
    Guid? SaleDraftId,
    List<PricingItemInputDto> Items,
    PricingPaymentPlanInputDto PaymentPlan,
    decimal OrderDiscount = 0m,
    decimal CampaignDiscount = 0m,
    RfmSegment? CustomerClvSegment = null
);

public record PricingLineSimulationResultDto(
    string ItemId,
    string ItemDescription,
    PricingLineType LineType,
    int Quantity,
    decimal UnitGrossPrice,
    decimal TotalGrossPrice,
    decimal AllocatedDiscount,
    decimal TotalNetPrice,
    decimal UnitNetPrice,
    decimal UnitCostBasis,
    decimal TotalCostBasis,
    PricingCostBasisType CostBasisType,
    decimal LineContributionAmount,
    decimal LineMarginPercent
);

public record PricingSimulationResultDto(
    Guid TenantId,
    Guid? BranchId,
    Guid CustomerId,
    Guid? SaleDraftId,
    decimal GrossListPrice,
    decimal TotalDiscountAmount,
    decimal NetSellingPrice,
    decimal EstimatedCostBasis,
    decimal EstimatedTaxes,
    decimal EstimatedCommission,
    decimal EstimatedPaymentCosts,
    decimal ProjectedContributionAmount,
    decimal ProjectedMarginPercent,
    decimal MaximumAllowedDiscountAmount,
    decimal MaximumAllowedDiscountPercent,
    PricingDecision Decision,
    List<PricingReasonCode> ReasonCodes,
    string InputHash,
    List<PricingLineSimulationResultDto> Lines,
    bool IsCostBasisAvailable
);

public record SaleReconciliationRequestDto(
    Guid TenantId,
    Guid SaleId,
    Guid PricingDecisionSnapshotId,
    decimal RealizedNetSellingPrice,
    decimal RealizedHistoricalCogs,
    decimal RealizedTaxes,
    decimal RealizedCommission,
    decimal RealizedPaymentCosts
);

public record SaleReconciliationResultDto(
    Guid SaleId,
    decimal RealizedContributionAmount,
    decimal RealizedMarginPercent,
    decimal MarginVarianceAmount,
    decimal MarginVariancePercent
);
