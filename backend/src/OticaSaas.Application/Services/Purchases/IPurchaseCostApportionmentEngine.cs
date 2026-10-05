using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Purchases
{
    public interface IPurchaseCostApportionmentEngine
    {
        CostApportionmentResult Calculate(CostApportionmentRequest request);
    }

    public record CostApportionmentRequest(
        string CostType,
        string AllocationMethod,
        decimal SourceAmount,
        int Precision,
        IReadOnlyList<ApportionmentItemRequest> Items
    );

    public record ApportionmentItemRequest(
        Guid ReconciliationItemId,
        decimal RecognizedQuantity,
        decimal RecognizedItemValue,
        decimal TotalWeightSnapshot,
        decimal? ManualAmount,
        decimal BonusQuantity = 0
    )
    {
        public decimal EconomicQuantity => RecognizedQuantity + BonusQuantity;
    }

    public record CostApportionmentResult(
        string CostType,
        decimal TotalAllocated,
        decimal FractionalRemainder,
        IReadOnlyList<ApportionmentItemResult> Allocations
    );

    public record ApportionmentItemResult(
        Guid ReconciliationItemId,
        decimal AllocationBasisValue,
        decimal CalculatedRawAmount,
        decimal AllocatedAmount,
        decimal FractionalRemainder,
        bool IsResidualAdjustment
    );
}
