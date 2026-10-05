using System;
using System.Collections.Generic;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Application.DataMigrations.Sales.Resolution;

namespace OticaSaas.Application.DataMigrations.Sales.Validation;

public record ValidationReport(
    bool IsValid,
    string Category, // ReadyForPromotion, HistoricalOnly, IgnoredWithJustification, Quarantined, Conflict, ManualReview
    List<string> ErrorCodes,
    List<string> Details);

public interface ISalesMigrationValidator
{
    ValidationReport ValidateAggregate(
        CanonicalSaleAggregate aggregate,
        ResolvedReferenceResult refs,
        List<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)> itemRefs);
}
