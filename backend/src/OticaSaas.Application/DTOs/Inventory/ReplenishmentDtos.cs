using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Inventory;

public record ReplenishmentItemDto(
    Guid ProductId,
    string ProductName,
    string? ProductSku,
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
    decimal InTransitQuantity,
    decimal PendingPurchasesQuantity,
    decimal CommittedDemandQuantity,
    decimal ProjectedQuantity,
    Guid? PolicyId,
    string Method,
    decimal MinimumStock,
    decimal MaximumStock,
    decimal SafetyStock,
    decimal ReorderPoint,
    int LeadTimeDays,
    decimal MinLotSize,
    decimal MultipleLotSize,
    decimal AverageDailyDemand,
    decimal SuggestedQuantity,
    string SuggestionType, // BUY, TRANSFER, NONE
    string StockStatus,    // STOCKOUT, BELOW_MINIMUM, NORMAL, EXCESS, NO_POLICY
    string CalculationReason,
    Guid? PreferredSupplierId,
    string? PreferredSupplierName,
    List<BranchAvailabilityDto> OtherBranchesAvailability,
    int PolicyVersion
);

public record BranchAvailabilityDto(
    Guid BranchId,
    string BranchName,
    string Cnpj,
    bool IsSameCompany,
    decimal AvailableQuantity,
    decimal ExcessQuantity
);

public record ReplenishmentKpisDto(
    int TotalBelowMinimum,
    int TotalStockout,
    int TotalBuySuggestions,
    int TotalTransferSuggestions,
    int TotalExcess,
    int TotalNoPolicy,
    decimal TotalCapitalNeeded
);

public record UpsertReplenishmentPolicyDto(
    Guid BranchId,
    Guid? WarehouseId,
    Guid ProductId,
    Guid? ProductVariantId,
    string Method,
    decimal MinimumStock,
    decimal MaximumStock,
    decimal SafetyStock,
    decimal? ReorderPoint,
    int LeadTimeDays,
    int ReviewPeriodDays,
    decimal MinLotSize,
    decimal MultipleLotSize,
    Guid? PreferredSupplierId,
    string? Notes,
    int? ExpectedVersion
);

public record ApproveReplenishmentSuggestionDto(
    Guid BranchId,
    Guid ProductId,
    string ActionType, // BUY ou TRANSFER
    decimal Quantity,
    Guid? PreferredSupplierId,
    Guid? SourceBranchId,
    string? Notes
);

public record IgnoreReplenishmentSuggestionDto(
    Guid BranchId,
    Guid ProductId,
    string Reason
);
