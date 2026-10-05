using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using OticaSaas.Application.Services.Purchases;

namespace OticaSaas.Api.Tests
{
    public class PurchaseCostApportionmentEngineTests
    {
        private readonly PurchaseCostApportionmentEngine _engine;

        public PurchaseCostApportionmentEngineTests()
        {
            _engine = new PurchaseCostApportionmentEngine();
        }

        [Fact]
        public void Calculate_ByValue_ExactApportionment()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, null),
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 300, 1, null)
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 40, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(40, result.TotalAllocated);
            Assert.Equal(10, result.Allocations[0].AllocatedAmount);
            Assert.Equal(30, result.Allocations[1].AllocatedAmount);
            Assert.DoesNotContain(result.Allocations, a => a.IsResidualAdjustment);
        }

        [Fact]
        public void Calculate_ByValue_WithCentAdjustment_HighestRemainderWins()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 1, null),
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 1, null),
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 1, null)
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(10, result.TotalAllocated);
            // 10 / 3 = 3.3333... The remainder is 0.0033... for all.
            // Basis is the same. Smallest ID wins the cent adjustment.
            
            var adjustedItem = result.Allocations.Single(a => a.IsResidualAdjustment);
            Assert.Equal(3.34m, adjustedItem.AllocatedAmount);
            
            var nonAdjusted = result.Allocations.Where(a => !a.IsResidualAdjustment).ToList();
            Assert.Equal(2, nonAdjusted.Count);
            Assert.All(nonAdjusted, a => Assert.Equal(3.33m, a.AllocatedAmount));
        }

        [Fact]
        public void Calculate_ByQuantity_ApportionsCorrectly()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, null),
                new ApportionmentItemRequest(Guid.NewGuid(), 3, 300, 1, null)
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "BY_QUANTITY", 40, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(40, result.TotalAllocated);
            Assert.Equal(10, result.Allocations[0].AllocatedAmount);
            Assert.Equal(30, result.Allocations[1].AllocatedAmount);
        }

        [Fact]
        public void Calculate_ByWeight_ApportionsCorrectly()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 2, null), // Weight 2
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 8, null)  // Weight 8
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "BY_WEIGHT", 50, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(50, result.TotalAllocated);
            Assert.Equal(10, result.Allocations[0].AllocatedAmount);
            Assert.Equal(40, result.Allocations[1].AllocatedAmount);
        }

        [Fact]
        public void Calculate_Manual_ValidSum_Succeeds()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, 15),
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, 25)
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "MANUAL", 40, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(40, result.TotalAllocated);
            Assert.Equal(15, result.Allocations[0].AllocatedAmount);
            Assert.Equal(25, result.Allocations[1].AllocatedAmount);
        }

        [Fact]
        public void Calculate_Manual_InvalidSum_ThrowsException()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, 15),
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 100, 1, 20)
            };
            
            var request = new CostApportionmentRequest("FREIGHT", "MANUAL", 40, 2, items);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => _engine.Calculate(request));
        }

        [Fact]
        public void Calculate_OrderIndependence_SameResult()
        {
            // Arrange
            var item1 = new ApportionmentItemRequest(Guid.Parse("11111111-1111-1111-1111-111111111111"), 1, 10, 1, null);
            var item2 = new ApportionmentItemRequest(Guid.Parse("22222222-2222-2222-2222-222222222222"), 1, 10, 1, null);
            var item3 = new ApportionmentItemRequest(Guid.Parse("33333333-3333-3333-3333-333333333333"), 1, 10, 1, null);

            var request1 = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10, 2, new[] { item1, item2, item3 });
            var request2 = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10, 2, new[] { item3, item1, item2 }); // Different order

            // Act
            var result1 = _engine.Calculate(request1);
            var result2 = _engine.Calculate(request2);

            // Assert
            var result1Ordered = result1.Allocations.OrderBy(a => a.ReconciliationItemId).ToList();
            var result2Ordered = result2.Allocations.OrderBy(a => a.ReconciliationItemId).ToList();

            for (int i = 0; i < 3; i++)
            {
                Assert.Equal(result1Ordered[i].AllocatedAmount, result2Ordered[i].AllocatedAmount);
                Assert.Equal(result1Ordered[i].IsResidualAdjustment, result2Ordered[i].IsResidualAdjustment);
            }
        }

        [Fact]
        public void Calculate_ByQuantity_WithBonusQuantity_UsesEconomicQuantity()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                // RecognizedQty 10, Bonus 0 -> Economic 10
                new ApportionmentItemRequest(Guid.NewGuid(), 10, 100, 1, null, 0),
                // RecognizedQty 10, Bonus 2 -> Economic 12
                new ApportionmentItemRequest(Guid.NewGuid(), 10, 100, 1, null, 2)
            };
            
            // Total Economic = 22. Requesting 44 FREIGHT.
            // Item 1 should get (10/22) * 44 = 20
            // Item 2 should get (12/22) * 44 = 24
            var request = new CostApportionmentRequest("FREIGHT", "BY_QUANTITY", 44, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(44, result.TotalAllocated);
            Assert.Equal(20, result.Allocations[0].AllocatedAmount);
            Assert.Equal(24, result.Allocations[1].AllocatedAmount);
        }

        [Fact]
        public void Calculate_MultipleResidues_ApportionsProperly()
        {
            // Arrange
            var items = new List<ApportionmentItemRequest>
            {
                // 10 items, we want to split 10.03
                // Each gets 1.003 -> allocated 1.00, remainder 0.003
                // We have 0.03 to distribute, so 3 items should get an extra 0.01.
            };
            for (int i=0; i<10; i++)
            {
                items.Add(new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 1, null, 0));
            }
            
            var request = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10.03m, 2, items);

            // Act
            var result = _engine.Calculate(request);

            // Assert
            Assert.Equal(10.03m, result.TotalAllocated);
            var adjustments = result.Allocations.Where(a => a.IsResidualAdjustment).ToList();
            Assert.Equal(3, adjustments.Count);
            Assert.All(adjustments, a => Assert.Equal(1.01m, a.AllocatedAmount));
            
            var noAdjustments = result.Allocations.Where(a => !a.IsResidualAdjustment).ToList();
            Assert.Equal(7, noAdjustments.Count);
            Assert.All(noAdjustments, a => Assert.Equal(1.00m, a.AllocatedAmount));
        }

        [Fact]
        public void Calculate_InvalidBases_ThrowsException()
        {
            // Empty items
            var requestEmpty = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10, 2, new List<ApportionmentItemRequest>());
            Assert.Throws<ArgumentException>(() => _engine.Calculate(requestEmpty));

            // Missing weight
            var itemsNoWeight = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 0, null, 0)
            };
            var requestNoWeight = new CostApportionmentRequest("FREIGHT", "BY_WEIGHT", 10, 2, itemsNoWeight);
            Assert.Throws<InvalidOperationException>(() => _engine.Calculate(requestNoWeight));

            // Negative manual allocation when source amount is positive
            var itemsNegativeManual = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 10, 1, -5, 0)
            };
            var requestNegativeManual = new CostApportionmentRequest("FREIGHT", "MANUAL", 10, 2, itemsNegativeManual);
            Assert.Throws<InvalidOperationException>(() => _engine.Calculate(requestNegativeManual));

            // Total basis zero
            var itemsZeroValue = new List<ApportionmentItemRequest>
            {
                new ApportionmentItemRequest(Guid.NewGuid(), 1, 0, 1, null, 0)
            };
            var requestZeroValue = new CostApportionmentRequest("FREIGHT", "BY_VALUE", 10, 2, itemsZeroValue);
            Assert.Throws<InvalidOperationException>(() => _engine.Calculate(requestZeroValue));
        }
    }
}
