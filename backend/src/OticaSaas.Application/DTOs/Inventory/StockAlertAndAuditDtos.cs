using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Inventory;

public record StockAlertItemDto(
    string Id,
    Guid TenantId,
    Guid BranchId,
    string BranchName,
    Guid? ProductId,
    string? ProductName,
    string? ProductSku,
    string Category,
    string Type,
    string Severity,
    string Title,
    string Description,
    string Status,
    string RecommendedAction,
    Guid? ReferenceId,
    string? ReferenceType,
    string? ReferenceNumber,
    DateTimeOffset DetectedAt,
    DateTimeOffset? AcknowledgedAt,
    Guid? AcknowledgedBy,
    string? AcknowledgedByName,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedBy,
    string? ResolutionNotes
);

public record StockAlertsKpisDto(
    int CriticalCount,
    int HighCount,
    int MediumCount,
    int LowCount,
    int OpenCount,
    int AwaitingActionCount,
    int OverdueCount,
    int ResolvedInPeriodCount,
    int IntegrityDiscrepanciesCount,
    int TotalAlerts
);

public record OperationalAuditItemDto(
    Guid MovementId,
    DateTimeOffset Date,
    string OperationType,
    Guid ProductId,
    string ProductName,
    string? Sku,
    string? VariantName,
    Guid BranchId,
    string BranchName,
    Guid? WarehouseId,
    string? WarehouseName,
    decimal PhysicalBefore,
    decimal PhysicalDelta,
    decimal PhysicalAfter,
    decimal ReservedBefore,
    decimal ReservedDelta,
    decimal ReservedAfter,
    decimal? UnitCost,
    decimal? ValueDelta,
    string? ReferenceType,
    Guid? ReferenceId,
    string? DocumentNumber,
    Guid? UserId,
    string? UserName,
    string? Reason,
    string? Notes,
    string Status,
    bool IsReversal,
    Guid? ReversalOfMovementId
);

public record StockAuditKpisDto(
    int TotalEventsInPeriod,
    int CriticalOperationsCount,
    int ApprovalsCount,
    int ReversalsCount,
    int AdjustmentsCount,
    int IntegrityEventsCount
);

public record StockIntegrityReconciliationDto(
    Guid ProductId,
    string ProductName,
    string? Sku,
    Guid BranchId,
    string BranchName,
    decimal CurrentStockBalancePhysical,
    decimal ReconciledLedgerSumPhysical,
    decimal DiscrepancyPhysical,
    decimal CurrentStockBalanceReserved,
    decimal ActiveReservationsSum,
    decimal DiscrepancyReserved,
    bool HasDiscrepancy,
    string Diagnosis,
    string RecommendedAction
);

public record StockAlertActionRequest(
    string Action, // ACKNOWLEDGE, RESOLVE, REOPEN
    string? Notes
);
