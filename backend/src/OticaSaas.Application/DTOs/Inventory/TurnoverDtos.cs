using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Inventory;

public record TurnoverItemDto(
    Guid ProductId,
    string ProductName,
    string? Sku,
    string? ProductType,
    Guid? BrandId,
    string? BrandName,
    Guid? CategoryId,
    string? CategoryName,
    Guid BranchId,
    string BranchName,
    decimal PhysicalQuantity,
    decimal AvailableQuantity,
    decimal ReservedQuantity,
    decimal QuantitySold,
    decimal GrossRevenue,
    decimal? TotalCogs,
    decimal? UnitCost,
    decimal? CurrentStockValue,
    decimal AverageValuedInventory,
    decimal? TurnoverRatio,
    decimal? AverageDailyDemand,
    decimal? CoverageDays,
    string CoverageStatus,
    string AbcClass,
    decimal CumulativeSharePercentage,
    string AbcCriterion,
    string? Notes
);

public record TurnoverKpisDto(
    decimal AverageTurnoverRatio,
    decimal AverageCoverageDays,
    decimal? TotalValuedStock,
    decimal? TotalCogsPeriod,
    int ClassACount,
    int ClassBCount,
    int ClassCCount,
    int NoSalesCount,
    int TotalProductsAnalyzed,
    int LowCoverageAlertCount,
    int ExcessCoverageCount
);

public record BranchTurnoverComparisonDto(
    Guid BranchId,
    string BranchName,
    decimal TotalPhysicalQuantity,
    decimal? TotalValuedStock,
    decimal TotalQuantitySold,
    decimal? TotalCogs,
    decimal AverageTurnoverRatio,
    decimal AverageCoverageDays,
    int ClassACount
);

public record TurnoverEvolutionDto(
    string PeriodLabel,
    decimal QuantitySold,
    decimal? Cogs,
    decimal AverageValuedStock,
    decimal? TurnoverRatio
);

public record TurnoverDetailDto(
    TurnoverItemDto Item,
    List<BranchStockBreakdownDto> BranchesBreakdown,
    List<TurnoverEvolutionDto> RecentPeriodsEvolution,
    string CalculationMethodology
);

public record BranchStockBreakdownDto(
    Guid BranchId,
    string BranchName,
    decimal PhysicalQuantity,
    decimal AvailableQuantity,
    decimal QuantitySold30Days,
    decimal? UnitCost,
    decimal? TotalCost
);
