using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Inventory;

public record DeadStockItemDto(
    Guid ProductId,
    string ProductName,
    string? ProductSku,
    string ProductType, // frame, sunglass, lens, contact_lens, accessory
    Guid? BrandId,
    string? BrandName,
    Guid? CategoryId,
    string? CategoryName,
    Guid BranchId,
    string BranchName,
    Guid? WarehouseId,
    string? WarehouseName,
    decimal CurrentPhysical,
    decimal ReservedQuantity,
    decimal BlockedQuantity,
    decimal QuarantineQuantity,
    decimal AvailableQuantity,
    DateTimeOffset? FirstReceivedAt,
    DateTimeOffset? LastReceivedAt,
    DateTimeOffset? LastMovementAt,
    DateTimeOffset? LastSaleAt,
    int? DaysSinceLastSale,
    int? DaysSinceLastMovement,
    int DaysInInventory,
    bool NeverSold,
    decimal? UnitCost,
    decimal? TotalCost,
    decimal? Price,
    decimal? TotalPrice,
    string Situation,       // NEVER_SOLD, NO_SALES, SLOW_MOVING, DEAD_STOCK, EXCESS_COVERAGE, RECENT_NO_HISTORY, ACTIVE
    string SituationLabel,  // Rótulo amigável
    string AgeRange,        // UP_TO_30, 31_TO_60, 61_TO_90, 91_TO_180, OVER_180
    decimal MinimumStock,
    decimal MaximumStock,
    decimal ExcessQuantity,
    List<RedistributionOpportunityDto> RedistributionOpportunities
);

public record RedistributionOpportunityDto(
    Guid TargetBranchId,
    string TargetBranchName,
    string TargetCnpj,
    bool IsSameCompany,
    decimal TargetAvailableQuantity,
    decimal TargetMinimumStock,
    decimal TargetSalesLast30Days,
    decimal SuggestedTransferQuantity,
    string Justification,
    string LegalClassification
);

public record DeadStockKpisDto(
    int TotalWithoutSales90Days,
    int TotalNeverSold,
    int TotalOver180Days,
    decimal? TotalCapitalTiedUp,
    int TotalExcessProducts,
    int TotalRedistributionOpportunities
);

public record RequestRedistributionDto(
    Guid ProductId,
    Guid SourceBranchId,
    Guid TargetBranchId,
    decimal Quantity,
    string? Justification
);
