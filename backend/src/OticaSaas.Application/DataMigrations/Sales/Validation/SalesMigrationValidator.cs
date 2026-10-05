using System;
using System.Collections.Generic;
using System.Linq;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Application.DataMigrations.Sales.Resolution;

namespace OticaSaas.Application.DataMigrations.Sales.Validation;

public sealed class SalesMigrationValidator : ISalesMigrationValidator
{
    private const decimal Tolerance = 0.01m;

    public ValidationReport ValidateAggregate(
        CanonicalSaleAggregate aggregate,
        ResolvedReferenceResult refs,
        List<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)> itemRefs)
    {
        var errors = new List<string>();
        var details = new List<string>();

        // 1. Check status policy
        if (aggregate.Sale.Status == "Unknown")
        {
            errors.Add("MIG-SALE-009");
            details.Add("Unknown sale status.");
        }

        if (aggregate.Sale.Status == "Open" || aggregate.Sale.Status == "Draft")
        {
            return new ValidationReport(true, "IgnoredWithJustification", errors, details);
        }

        // 2. Resolve client reference
        if (!refs.CustomerResolved)
        {
            errors.Add("MIG-SALE-001");
            details.Add($"Customer reference not resolved: {aggregate.Sale.CustomerReference}");
        }

        // 3. Resolve seller and branch
        if (!refs.SellerResolved)
        {
            errors.Add("MIG-SALE-007");
            details.Add($"Seller reference not resolved: {aggregate.Sale.SellerReference}");
        }

        if (!refs.BranchResolved)
        {
            errors.Add("MIG-SALE-008");
            details.Add($"Branch reference not resolved: {aggregate.Sale.BranchCandidate}");
        }

        // 4. Resolve products/variants
        for (int i = 0; i < aggregate.Items.Count; i++)
        {
            var item = aggregate.Items[i];
            var resolved = itemRefs[i];

            if (!resolved.ProductResolved)
            {
                errors.Add("MIG-SALE-002");
                details.Add($"Product reference not resolved for item {item.SourcePrimaryKey}: {item.SourceProductKey}");
            }

            if (!string.IsNullOrEmpty(item.SourceVariantKey) && !resolved.VariantResolved)
            {
                errors.Add("MIG-SALE-003");
                details.Add($"Variant reference not resolved for grade {item.SourceVariantKey} (silent fallback forbidden)");
            }
        }

        // 5. Incomplete aggregate validation
        if (aggregate.Items.Count == 0)
        {
            errors.Add("MIG-SALE-011");
            details.Add("Sale has no items.");
        }

        // 6. Mathematical validation (Decimal, AwayFromZero, tolerance 0.01)
        decimal computedItemsTotal = 0m;
        foreach (var item in aggregate.Items)
        {
            decimal expectedItemTotal = Math.Round(item.Quantity * item.UnitPrice - item.DiscountAmount + item.SurchargeAmount, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(expectedItemTotal - item.LineTotal) > Tolerance)
            {
                errors.Add("MIG-SALE-004");
                details.Add($"Math divergence on item {item.SourcePrimaryKey}: expected {expectedItemTotal}, got {item.LineTotal}");
            }
            computedItemsTotal += item.LineTotal;
        }

        decimal expectedSaleTotal = Math.Round(computedItemsTotal - aggregate.Sale.DiscountAmount + aggregate.Sale.SurchargeAmount, 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(expectedSaleTotal - aggregate.Sale.TotalAmount) > Tolerance)
        {
            errors.Add("MIG-SALE-004");
            details.Add($"Math divergence on header: expected {expectedSaleTotal}, got {aggregate.Sale.TotalAmount}");
        }

        // 7. Financial validation & coverage
        if (aggregate.Sale.Status == "Cancelled")
        {
            // Cancelled sales should be finance neutral
            decimal activePayments = aggregate.Payments.Sum(p => p.Amount);
            decimal activeReceivables = aggregate.Receivables.Where(r => r.Status != "Cancelled" && r.Status != "Reversed").Sum(r => r.PrincipalAmount);
            if (activePayments > 0 || activeReceivables > 0)
            {
                errors.Add("MIG-SALE-005");
                details.Add("Cancelled sale has active payments or active receivables.");
            }
        }
        else
        {
            // Regular math & finance reconciliation
            decimal paymentsApplied = aggregate.Payments.Sum(p => p.Amount);
            decimal outstandingPrincipal = aggregate.Receivables
                .Where(r => r.Status == "Pending" || r.Status == "Unpaid" || r.Status == "Overdue")
                .Sum(r => r.PrincipalAmount);

            decimal financialCoverage = Math.Round(paymentsApplied + outstandingPrincipal, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(financialCoverage - aggregate.Sale.TotalAmount) > Tolerance)
            {
                errors.Add("MIG-SALE-005");
                details.Add($"Financial coverage mismatch: expected total {aggregate.Sale.TotalAmount}, got coverage {financialCoverage}");
            }
        }

        // Determine Category
        string category = "ReadyForPromotion";
        if (aggregate.Sale.Status == "Cancelled")
        {
            category = "HistoricalOnly";
        }

        if (aggregate.Sale.Status == "Returned" || aggregate.Sale.Status == "PartiallyReturned")
        {
            // Returned / PartiallyReturned goes to ManualReview due to lack of return tables details
            category = "ManualReview";
        }

        if (errors.Any())
        {
            // Quarantined is used if there are critical missing references or math/finance failures
            category = "Quarantined";
        }

        return new ValidationReport(errors.Count == 0, category, errors, details);
    }
}
