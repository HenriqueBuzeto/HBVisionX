using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Application.Services.Purchases
{
    public class PurchaseCostApportionmentEngine : IPurchaseCostApportionmentEngine
    {
        public CostApportionmentResult Calculate(CostApportionmentRequest request)
        {
            if (request.Items == null || !request.Items.Any())
                throw new ArgumentException("Items list cannot be empty for apportionment.");

            if (request.Precision < 0 || request.Precision > 6)
                throw new ArgumentException("Precision must be between 0 and 6.");

            var allocations = new List<ApportionmentItemResult>();
            var activeItems = request.Items.Where(i => i.EconomicQuantity > 0).ToList();

            if (request.SourceAmount == 0 || !activeItems.Any())
            {
                foreach (var item in request.Items)
                {
                    allocations.Add(new ApportionmentItemResult(
                        ReconciliationItemId: item.ReconciliationItemId,
                        AllocationBasisValue: 0,
                        CalculatedRawAmount: 0,
                        AllocatedAmount: 0,
                        FractionalRemainder: 0,
                        IsResidualAdjustment: false
                    ));
                }
                return new CostApportionmentResult(request.CostType, 0, 0, allocations);
            }

            if (request.AllocationMethod == "MANUAL")
            {
                return CalculateManual(request);
            }

            decimal totalBasis = 0;
            foreach (var item in activeItems)
            {
                var basis = GetBasisValue(request.AllocationMethod, item);
                if (basis < 0)
                    throw new InvalidOperationException($"Basis value cannot be negative. Method: {request.AllocationMethod}");
                totalBasis += basis;
            }

            if (totalBasis == 0)
                throw new InvalidOperationException($"Total basis value is zero for method {request.AllocationMethod}. Cannot apportion costs.");

            decimal totalAllocated = 0;
            var interimResults = new List<InterimResult>();

            foreach (var item in request.Items)
            {
                if (item.EconomicQuantity <= 0)
                {
                    allocations.Add(new ApportionmentItemResult(item.ReconciliationItemId, 0, 0, 0, 0, false));
                    continue;
                }

                var basis = GetBasisValue(request.AllocationMethod, item);
                var rawAmount = request.SourceAmount * (basis / totalBasis);
                var allocated = Math.Round(rawAmount, request.Precision, MidpointRounding.AwayFromZero);
                var remainder = rawAmount - allocated;

                interimResults.Add(new InterimResult
                {
                    ItemId = item.ReconciliationItemId,
                    Basis = basis,
                    RawAmount = rawAmount,
                    Allocated = allocated,
                    FractionalRemainder = remainder
                });

                totalAllocated += allocated;
            }

            decimal difference = request.SourceAmount - totalAllocated;

            // Apply residual adjustments if there is a difference
            if (difference != 0)
            {
                decimal smallestUnit = 1m / (decimal)Math.Pow(10, request.Precision);
                int steps = (int)Math.Abs(difference / smallestUnit);
                decimal adjustmentUnit = difference > 0 ? smallestUnit : -smallestUnit;

                // Sort by: Highest fractional remainder, then Highest basis, then Lowest ID
                // To benefit items that "lost" the most during rounding
                var sortedForAdjustment = interimResults
                    .OrderByDescending(r => r.FractionalRemainder) // Highest remainder (needs more positive adjustment)
                    .ThenByDescending(r => r.Basis)                // Highest basis
                    .ThenBy(r => r.ItemId)                         // Stable tie-breaker
                    .ToList();

                // If difference is negative (we allocated too much), we need to take away from items 
                // that gained the most during rounding.
                if (difference < 0)
                {
                    sortedForAdjustment = interimResults
                        .OrderBy(r => r.FractionalRemainder) // Lowest remainder (gained the most, so take away from them)
                        .ThenByDescending(r => r.Basis)
                        .ThenBy(r => r.ItemId)
                        .ToList();
                }

                for (int i = 0; i < steps; i++)
                {
                    var target = sortedForAdjustment[i % sortedForAdjustment.Count];
                    target.Allocated += adjustmentUnit;
                    target.IsResidualAdjustment = true;
                }
            }

            foreach (var r in interimResults)
            {
                allocations.Add(new ApportionmentItemResult(
                    ReconciliationItemId: r.ItemId,
                    AllocationBasisValue: r.Basis,
                    CalculatedRawAmount: r.RawAmount,
                    AllocatedAmount: r.Allocated,
                    FractionalRemainder: r.FractionalRemainder,
                    IsResidualAdjustment: r.IsResidualAdjustment
                ));
            }

            // Keep the original order of request items
            var finalAllocations = request.Items
                .Select(reqItem => allocations.First(a => a.ReconciliationItemId == reqItem.ReconciliationItemId))
                .ToList();

            return new CostApportionmentResult(
                request.CostType,
                request.SourceAmount,
                0,
                finalAllocations
            );
        }

        private CostApportionmentResult CalculateManual(CostApportionmentRequest request)
        {
            var allocations = new List<ApportionmentItemResult>();
            decimal totalManual = 0;

            foreach (var item in request.Items)
            {
                var manualAmount = item.ManualAmount ?? 0;
                if (manualAmount < 0 && request.SourceAmount > 0)
                    throw new InvalidOperationException($"Manual allocation for item {item.ReconciliationItemId} cannot be negative.");
                    
                totalManual += manualAmount;

                allocations.Add(new ApportionmentItemResult(
                    ReconciliationItemId: item.ReconciliationItemId,
                    AllocationBasisValue: 0,
                    CalculatedRawAmount: manualAmount,
                    AllocatedAmount: manualAmount,
                    FractionalRemainder: 0,
                    IsResidualAdjustment: false
                ));
            }

            if (totalManual != request.SourceAmount)
                throw new InvalidOperationException($"Total manual allocation ({totalManual}) does not match source amount ({request.SourceAmount}).");

            return new CostApportionmentResult(
                request.CostType,
                request.SourceAmount,
                0,
                allocations
            );
        }

        private decimal GetBasisValue(string method, ApportionmentItemRequest item)
        {
            return method switch
            {
                "BY_VALUE" => item.RecognizedItemValue,
                "BY_QUANTITY" => item.EconomicQuantity,
                "BY_WEIGHT" => item.TotalWeightSnapshot > 0 ? item.TotalWeightSnapshot : throw new InvalidOperationException($"Item {item.ReconciliationItemId} has invalid weight for BY_WEIGHT allocation."),
                _ => throw new ArgumentException($"Unknown allocation method: {method}")
            };
        }

        private class InterimResult
        {
            public Guid ItemId { get; set; }
            public decimal Basis { get; set; }
            public decimal RawAmount { get; set; }
            public decimal Allocated { get; set; }
            public decimal FractionalRemainder { get; set; }
            public bool IsResidualAdjustment { get; set; }
        }
    }
}
