using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Financial;

public sealed record DreReportFilter(
    Guid TenantId,
    DateOnly StartDate,
    DateOnly EndDate,
    Guid? BranchId = null,
    IReadOnlyList<Guid>? AllowedBranchIds = null,
    bool CanViewSensitiveData = true
);

public sealed record DreEconomicCoverageDto(
    int TotalSalesCount,
    int TotalSaleItemsCount,
    int SalesItemsWithFinalCost,
    int SalesItemsUnavailableCost,
    decimal RevenueWithFinalCost,
    decimal RevenueWithoutFinalCost,
    decimal CostCoveragePercent,
    int TotalPayablesCount,
    int ClassifiedPayablesCount,
    int UnclassifiedPayablesCount,
    decimal ClassifiedPayablesAmount,
    decimal UnclassifiedPayablesAmount,
    decimal ExpenseClassificationPercent,
    string OverallStatus, // "COMPLETE", "PARTIAL", "UNAVAILABLE"
    IReadOnlyList<string> IncompleteReasons
);

public sealed record DreLineDto(
    string Code,
    string Label,
    int Level,
    decimal? Value,
    decimal? Percentage, // % em relação à Receita Líquida (ou Bruta conforme aplicável)
    string Status, // "AVAILABLE", "PARTIAL", "UNAVAILABLE"
    bool IsSubtotal,
    bool IsTotal,
    bool DrillDownAvailable,
    string? DrillDownTarget = null,
    IReadOnlyList<DreLineDto>? Children = null
);

public sealed record DreSectionDto(
    string Code,
    string Label,
    int Order,
    IReadOnlyList<DreLineDto> Lines
);

public sealed record DreMetadataDto(
    string TenantName,
    string BranchScopeLabel,
    DateOnly StartDate,
    DateOnly EndDate,
    string Regime,
    DateTimeOffset GeneratedAt,
    string GeneratedBy,
    bool CanViewSensitiveData
);

public sealed record DreStatementDto(
    DreMetadataDto Metadata,
    DreEconomicCoverageDto Coverage,
    IReadOnlyList<DreSectionDto> Sections,
    DreSummaryDto Summary
);

public sealed record DreSummaryDto(
    decimal? GrossRevenue,
    decimal? Deductions,
    decimal? NetRevenue,
    decimal? Cogs,
    decimal? GrossProfit,
    decimal? GrossMarginPercent,
    decimal? OperatingExpenses,
    decimal? OperatingResult,
    decimal? OperatingMarginPercent,
    decimal? NetFinancialResult,
    string OverallStatus
);
