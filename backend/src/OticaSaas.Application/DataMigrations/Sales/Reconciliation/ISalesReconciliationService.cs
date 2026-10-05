using System;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Reconciliation;

public record ReconciliationReport(
    bool MathematicalReconciled,
    bool FinancialReconciled,
    decimal ExpectedSaleTotal,
    decimal ActualSaleTotal,
    decimal ExpectedFinancialCoverage,
    decimal MismatchAmount);

public interface ISalesReconciliationService
{
    ReconciliationReport ReconcileAggregate(CanonicalSaleAggregate aggregate);
}
