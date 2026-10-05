using System;
using System.Linq;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Reconciliation;

public sealed class SalesReconciliationService : ISalesReconciliationService
{
    private const decimal Tolerance = 0.01m;

    public ReconciliationReport ReconcileAggregate(CanonicalSaleAggregate aggregate)
    {
        // 1. Math check
        decimal computedItemsTotal = 0m;
        foreach (var item in aggregate.Items)
        {
            decimal expectedItemTotal = Math.Round(item.Quantity * item.UnitPrice - item.DiscountAmount + item.SurchargeAmount, 2, MidpointRounding.AwayFromZero);
            computedItemsTotal += expectedItemTotal;
        }

        decimal expectedSaleTotal = Math.Round(computedItemsTotal - aggregate.Sale.DiscountAmount + aggregate.Sale.SurchargeAmount, 2, MidpointRounding.AwayFromZero);
        bool mathReconciled = Math.Abs(expectedSaleTotal - aggregate.Sale.TotalAmount) <= Tolerance;

        // 2. Financial check
        decimal expectedFinancialCoverage = 0m;
        bool finReconciled = false;

        if (aggregate.Sale.Status == "Cancelled")
        {
            decimal activePayments = aggregate.Payments.Sum(p => p.Amount);
            decimal activeReceivables = aggregate.Receivables.Where(r => r.Status != "Cancelled" && r.Status != "Reversed").Sum(r => r.PrincipalAmount);
            expectedFinancialCoverage = Math.Round(activePayments + activeReceivables, 2, MidpointRounding.AwayFromZero);
            finReconciled = expectedFinancialCoverage == 0m;
        }
        else
        {
            decimal paymentsApplied = aggregate.Payments.Sum(p => p.Amount);
            decimal outstandingPrincipal = aggregate.Receivables
                .Where(r => r.Status == "Pending" || r.Status == "Unpaid" || r.Status == "Overdue")
                .Sum(r => r.PrincipalAmount);

            expectedFinancialCoverage = Math.Round(paymentsApplied + outstandingPrincipal, 2, MidpointRounding.AwayFromZero);
            finReconciled = Math.Abs(expectedFinancialCoverage - aggregate.Sale.TotalAmount) <= Tolerance;
        }

        decimal mismatch = Math.Abs(expectedFinancialCoverage - aggregate.Sale.TotalAmount);

        return new ReconciliationReport(
            MathematicalReconciled: mathReconciled,
            FinancialReconciled: finReconciled,
            ExpectedSaleTotal: expectedSaleTotal,
            ActualSaleTotal: aggregate.Sale.TotalAmount,
            ExpectedFinancialCoverage: expectedFinancialCoverage,
            MismatchAmount: mismatch
        );
    }
}
