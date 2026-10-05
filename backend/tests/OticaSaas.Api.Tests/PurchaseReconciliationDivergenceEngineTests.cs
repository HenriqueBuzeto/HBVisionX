using System;
using System.Collections.Generic;
using System.Linq;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Application.Services.Purchases.Models;
using OticaSaas.Domain.Constants;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationDivergenceEngineTests
    {
        private readonly PurchaseReconciliationDivergenceEngine _engine;
        private readonly Guid _tenantId = Guid.NewGuid();
        private readonly Guid _branchId = Guid.NewGuid();
        private readonly Guid _supplierInvoiceId = Guid.NewGuid();
        private readonly Guid _reconciliationId = Guid.NewGuid();

        public PurchaseReconciliationDivergenceEngineTests()
        {
            _engine = new PurchaseReconciliationDivergenceEngine();
        }

        private PurchaseReconciliationSnapshot CreateSnapshot(
            PurchaseReconciliationToleranceSnapshot tolerances,
            params PurchaseReconciliationItemSnapshot[] items)
        {
            return new PurchaseReconciliationSnapshot(
                ReconciliationId: _reconciliationId,
                SourceVersion: 1,
                TenantId: _tenantId,
                BranchId: _branchId,
                SupplierInvoiceId: _supplierInvoiceId,
                Items: items,
                Tolerances: tolerances
            );
        }

        private PurchaseReconciliationItemSnapshot CreateItem(
            Guid id,
            decimal orderedQty,
            decimal invoicedQty,
            decimal receivedQty,
            decimal orderedPrice,
            decimal invoicedPrice,
            decimal? recognizedPrice = null,
            decimal conversionFactor = 1m,
            decimal acceptedQty = 0m,
            decimal quarantineQty = 0m,
            decimal rejectedQty = 0m,
            Guid? orderItemId = null,
            Guid? productId = null)
        {
            return new PurchaseReconciliationItemSnapshot(
                ReconciliationItemId: id,
                PurchaseOrderItemId: orderItemId,
                SupplierInvoiceItemId: Guid.NewGuid(),
                ProductId: productId ?? Guid.NewGuid(),
                ProductVariantId: null,
                OrderedUnit: "UN",
                InvoicedUnit: "UN",
                StockUnit: "UN",
                ConversionFactor: conversionFactor,
                OrderedQuantity: orderedQty,
                InvoicedQuantity: invoicedQty,
                ReceivedQuantity: receivedQty,
                AcceptedQuantity: acceptedQty == 0 ? receivedQty : acceptedQty,
                QuarantineQuantity: quarantineQty,
                RejectedQuantity: rejectedQty,
                OrderedUnitPrice: orderedPrice,
                InvoicedUnitPrice: invoicedPrice,
                RecognizedUnitPrice: recognizedPrice
            );
        }

        [Fact]
        public void Detect_PerfectMatch_ReturnsNoDivergences()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);
            var item = CreateItem(Guid.NewGuid(), 10, 10, 10, 100, 100, 100, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            Assert.Empty(result.Divergences);
            Assert.NotNull(result.DetectionHash);
            Assert.Equal(1, result.SourceVersion);
        }

        [Fact]
        public void Detect_MissingQuantity_ReturnsReceivedUnderInvoice()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);
            var item = CreateItem(Guid.NewGuid(), 10, 10, 8, 100, 100, 100, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            Assert.Single(result.Divergences);
            var div = result.Divergences.First();
            Assert.Equal(DivergenceCode.ReceivedQuantityUnderInvoice, div.Code);
            Assert.Equal(10m, div.ExpectedValue);
            Assert.Equal(8m, div.ActualValue);
            Assert.Equal(2m, div.AbsoluteDifference);
        }

        [Fact]
        public void Detect_InvoiceOverOrder_ReturnsInvoicedOverOrder()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);
            var item = CreateItem(Guid.NewGuid(), 10, 12, 12, 100, 100, 100, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            Assert.Single(result.Divergences);
            var div = result.Divergences.First();
            Assert.Equal(DivergenceCode.InvoicedQuantityOverOrder, div.Code);
        }

        [Fact]
        public void Detect_AcceptedWithRejections_ReturnsCoherentDivergences()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);
            // Received 10, Accepted 8, Quarantine 1, Rejected 1
            var item = CreateItem(Guid.NewGuid(), 10, 10, 10, 100, 100, 100, acceptedQty: 8, quarantineQty: 1, rejectedQty: 1, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            Assert.Equal(3, result.Divergences.Count);
            Assert.Contains(result.Divergences, d => d.Code == DivergenceCode.AcceptedQuantityUnderReceived);
            Assert.Contains(result.Divergences, d => d.Code == DivergenceCode.RejectedQuantity);
            Assert.Contains(result.Divergences, d => d.Code == DivergenceCode.QuarantinedQuantity);
        }

        [Fact]
        public void Detect_PriceWithinTolerance_ReturnsNoCritical()
        {
            // Tolerance of $5.00 OR 5% 
            // In Engine we use AND for blocking, but we check if both exceed to flag it.
            var tolerances = new PurchaseReconciliationToleranceSnapshot(5m, 5m, 5m, 5m); 
            
            // Expected 100, Actual 103 (Diff is 3, 3%). Both within 5m/5%.
            var item = CreateItem(Guid.NewGuid(), 10, 10, 10, 100, 103, 103, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            // Since both abs and pct tolerances are NOT exceeded, it doesn't emit divergence.
            Assert.Empty(result.Divergences);
        }

        [Fact]
        public void Detect_PriceExceedsTolerance_ReturnsPriceMismatch()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(5m, 5m, 5m, 5m); 
            
            // Expected 100, Actual 110 (Diff is 10, 10%). Exceeds both 5m/5%.
            var item = CreateItem(Guid.NewGuid(), 10, 10, 10, 100, 110, 110, orderItemId: Guid.NewGuid());
            var snapshot = CreateSnapshot(tolerances, item);

            var result = _engine.Detect(snapshot);

            Assert.Single(result.Divergences);
            var div = result.Divergences.First();
            Assert.Equal(DivergenceCode.OrderInvoicePriceMismatch, div.Code);
        }

        [Fact]
        public void Detect_DeterministicHash_SameInputsYieldSameHash()
        {
            var tolerances = new PurchaseReconciliationToleranceSnapshot(0, 0, 0, 0);
            var itemId1 = Guid.NewGuid();
            var itemId2 = Guid.NewGuid();
            var item1 = CreateItem(itemId1, 10, 10, 8, 100, 100, 100, orderItemId: Guid.NewGuid());
            var item2 = CreateItem(itemId2, 10, 12, 12, 100, 110, 110, orderItemId: Guid.NewGuid());

            var snapshot1 = CreateSnapshot(tolerances, item1, item2);
            var snapshot2 = CreateSnapshot(tolerances, item2, item1); // Different order in list

            var result1 = _engine.Detect(snapshot1);
            var result2 = _engine.Detect(snapshot2);

            Assert.Equal(result1.DetectionHash, result2.DetectionHash);
            
            // Assert orders were deterministic
            Assert.Equal(result1.Divergences.Count, result2.Divergences.Count);
        }
    }
}
