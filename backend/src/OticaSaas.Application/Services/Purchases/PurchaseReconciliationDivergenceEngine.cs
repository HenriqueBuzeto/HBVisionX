using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OticaSaas.Application.Services.Purchases.Models;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Application.Services.Purchases
{
    public class PurchaseReconciliationDivergenceEngine : IPurchaseReconciliationDivergenceEngine
    {
        public ReconciliationDivergenceResult Detect(PurchaseReconciliationSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            var divergences = new List<DetectedReconciliationDivergence>();

            // Ensure processing order is deterministic
            var sortedItems = snapshot.Items
                .OrderBy(i => i.ReconciliationItemId)
                .ToList();

            foreach (var item in sortedItems)
            {
                CheckProductAndVariant(item, divergences);
                CheckUnitsAndConversion(item, divergences);
                CheckQuantities(snapshot.Tolerances, item, divergences);
                CheckPrices(snapshot.Tolerances, item, divergences);
            }

            var detectionHash = ComputeDetectionHash(snapshot.ReconciliationId, snapshot.SourceVersion, divergences);

            return new ReconciliationDivergenceResult(
                SourceVersion: snapshot.SourceVersion,
                DetectionHash: detectionHash,
                Divergences: divergences
            );
        }

        private void CheckProductAndVariant(PurchaseReconciliationItemSnapshot item, List<DetectedReconciliationDivergence> divergences)
        {
            if (item.ProductId == null)
            {
                divergences.Add(CreateDivergence(
                    item, DivergenceCode.ProductMismatch, DivergenceCategory.Product, DivergenceSeverity.Critical,
                    null, null, null, null, true,
                    new Dictionary<string, object?> { { "Reason", "Product is not linked" } }));
            }
        }

        private void CheckUnitsAndConversion(PurchaseReconciliationItemSnapshot item, List<DetectedReconciliationDivergence> divergences)
        {
            if (string.IsNullOrWhiteSpace(item.InvoicedUnit))
            {
                divergences.Add(CreateDivergence(
                    item, DivergenceCode.UnitMismatch, DivergenceCategory.Product, DivergenceSeverity.Critical,
                    null, null, null, null, true,
                    new Dictionary<string, object?> { { "Reason", "Invoiced unit is missing" } }));
            }

            if (item.ConversionFactor <= 0)
            {
                divergences.Add(CreateDivergence(
                    item, DivergenceCode.ConversionFactorMismatch, DivergenceCategory.Product, DivergenceSeverity.Critical,
                    1m, item.ConversionFactor, null, null, true,
                    new Dictionary<string, object?> { { "Reason", "Conversion factor must be greater than zero" } }));
            }
        }

        private void CheckQuantities(PurchaseReconciliationToleranceSnapshot tolerances, PurchaseReconciliationItemSnapshot item, List<DetectedReconciliationDivergence> divergences)
        {
            // 1. Order Item Missing In Invoice
            if (item.PurchaseOrderItemId.HasValue && item.InvoicedQuantity == 0 && item.OrderedQuantity > 0)
            {
                divergences.Add(CreateDivergence(item, DivergenceCode.OrderItemMissingInInvoice, DivergenceCategory.Quantity, DivergenceSeverity.Warning,
                    item.OrderedQuantity, item.InvoicedQuantity, item.OrderedQuantity, 100m, false));
                return; // Prevent other checks if completely missing from invoice
            }

            // 2. Unexpected Invoice Item (Invoiced but not Ordered)
            if (!item.PurchaseOrderItemId.HasValue && item.InvoicedQuantity > 0)
            {
                divergences.Add(CreateDivergence(item, DivergenceCode.UnexpectedInvoiceItem, DivergenceCategory.Quantity, DivergenceSeverity.Critical,
                    0, item.InvoicedQuantity, item.InvoicedQuantity, 100m, true));
            }

            // 3. Invoiced Quantity vs Ordered Quantity
            if (item.PurchaseOrderItemId.HasValue)
            {
                CheckDifference(item, DivergenceCode.InvoicedQuantityOverOrder, DivergenceCode.InvoicedQuantityUnderOrder,
                    DivergenceCategory.Quantity, item.OrderedQuantity, item.InvoicedQuantity, tolerances.QuantityAbsoluteTolerance, tolerances.QuantityPercentageTolerance, divergences);
            }

            // 4. Received Quantity vs Invoiced Quantity (Convert invoiced to stock units using conversion factor)
            decimal expectedReceivedQuantity = item.InvoicedQuantity * item.ConversionFactor;
            CheckDifference(item, DivergenceCode.ReceivedQuantityOverInvoice, DivergenceCode.ReceivedQuantityUnderInvoice,
                DivergenceCategory.Quantity, expectedReceivedQuantity, item.ReceivedQuantity, tolerances.QuantityAbsoluteTolerance, tolerances.QuantityPercentageTolerance, divergences);

            // 5. Accepted vs Received
            if (item.AcceptedQuantity < item.ReceivedQuantity)
            {
                divergences.Add(CreateDivergence(item, DivergenceCode.AcceptedQuantityUnderReceived, DivergenceCategory.Quantity, DivergenceSeverity.Warning,
                    item.ReceivedQuantity, item.AcceptedQuantity, item.ReceivedQuantity - item.AcceptedQuantity, CalculatePercentage(item.ReceivedQuantity, item.AcceptedQuantity), false));
            }

            // 6. Rejected Quantity
            if (item.RejectedQuantity > 0)
            {
                divergences.Add(CreateDivergence(item, DivergenceCode.RejectedQuantity, DivergenceCategory.Quantity, DivergenceSeverity.Critical,
                    0, item.RejectedQuantity, item.RejectedQuantity, 100m, true));
            }

            // 7. Quarantined Quantity
            if (item.QuarantineQuantity > 0)
            {
                divergences.Add(CreateDivergence(item, DivergenceCode.QuarantinedQuantity, DivergenceCategory.Quantity, DivergenceSeverity.Warning,
                    0, item.QuarantineQuantity, item.QuarantineQuantity, 100m, false));
            }
        }

        private void CheckPrices(PurchaseReconciliationToleranceSnapshot tolerances, PurchaseReconciliationItemSnapshot item, List<DetectedReconciliationDivergence> divergences)
        {
            if (item.PurchaseOrderItemId.HasValue)
            {
                CheckDifference(item, DivergenceCode.OrderInvoicePriceMismatch, DivergenceCode.OrderInvoicePriceMismatch,
                    DivergenceCategory.Price, item.OrderedUnitPrice, item.InvoicedUnitPrice, tolerances.PriceAbsoluteTolerance, tolerances.PricePercentageTolerance, divergences);
            }

            if (item.RecognizedUnitPrice.HasValue && item.RecognizedUnitPrice.Value != item.InvoicedUnitPrice)
            {
                CheckDifference(item, DivergenceCode.RecognizedPriceMismatch, DivergenceCode.RecognizedPriceMismatch,
                    DivergenceCategory.Price, item.InvoicedUnitPrice, item.RecognizedUnitPrice.Value, tolerances.PriceAbsoluteTolerance, tolerances.PricePercentageTolerance, divergences);
            }
        }

        private void CheckDifference(
            PurchaseReconciliationItemSnapshot item, 
            string overCode, 
            string underCode, 
            string category,
            decimal expected, 
            decimal actual, 
            decimal absTol, 
            decimal pctTol, 
            List<DetectedReconciliationDivergence> divergences)
        {
            decimal diff = actual - expected;
            if (diff == 0) return;

            decimal absDiff = Math.Abs(diff);
            decimal pctDiff = CalculatePercentage(expected, actual);

            // User requirement: "divergente apenas quando exceder ambos os limites configurados"
            if (absDiff > absTol && pctDiff > pctTol)
            {
                string code = diff > 0 ? overCode : underCode;
                string severity = DetermineSeverity(absDiff, absTol, pctDiff, pctTol);
                bool blocks = severity == DivergenceSeverity.Critical;

                divergences.Add(CreateDivergence(item, code, category, severity, expected, actual, absDiff, pctDiff, blocks));
            }
        }

        private string DetermineSeverity(decimal absDiff, decimal absTol, decimal pctDiff, decimal pctTol)
        {
            // Simple heuristic: If it's more than double the tolerance, it's critical, else warning.
            // In a real scenario, this would come from the tenant's policy snapshot.
            if (absTol == 0 && pctTol == 0) return DivergenceSeverity.Critical;

            bool isCritical = false;
            if (absTol > 0 && absDiff > (absTol * 2)) isCritical = true;
            if (pctTol > 0 && pctDiff > (pctTol * 2)) isCritical = true;

            return isCritical ? DivergenceSeverity.Critical : DivergenceSeverity.Warning;
        }

        private decimal CalculatePercentage(decimal expected, decimal actual)
        {
            if (expected == 0) return 100m;
            return Math.Abs((actual - expected) / expected) * 100m;
        }

        private DetectedReconciliationDivergence CreateDivergence(
            PurchaseReconciliationItemSnapshot item, string code, string category, string severity,
            decimal? expected, decimal? actual, decimal? absDiff, decimal? pctDiff, bool blocks,
            IReadOnlyDictionary<string, object?>? metadata = null)
        {
            return new DetectedReconciliationDivergence(
                ReconciliationItemId: item.ReconciliationItemId,
                Code: code,
                Category: category,
                Severity: severity,
                ExpectedValue: expected,
                ActualValue: actual,
                AbsoluteDifference: absDiff,
                PercentageDifference: pctDiff,
                BlocksApproval: blocks,
                Metadata: metadata ?? new Dictionary<string, object?>()
            );
        }

        private string ComputeDetectionHash(Guid reconciliationId, long sourceVersion, List<DetectedReconciliationDivergence> divergences)
        {
            var sb = new StringBuilder();
            sb.Append(reconciliationId.ToString("N"));
            sb.Append(sourceVersion);

            // Sort divergences to ensure deterministic hash
            var sortedDivs = divergences
                .OrderBy(d => d.ReconciliationItemId)
                .ThenBy(d => d.Code)
                .ToList();

            foreach (var div in sortedDivs)
            {
                sb.Append(div.ReconciliationItemId?.ToString("N") ?? "null");
                sb.Append(div.Code);
                sb.Append(div.Severity);
                sb.Append(div.ExpectedValue?.ToString(CultureInfo.InvariantCulture) ?? "null");
                sb.Append(div.ActualValue?.ToString(CultureInfo.InvariantCulture) ?? "null");
            }

            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
            return Convert.ToBase64String(bytes);
        }
    }
}
