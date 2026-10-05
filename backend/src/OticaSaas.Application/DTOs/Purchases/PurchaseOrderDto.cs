using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public record PurchaseOrderDto(
    Guid Id,
    Guid BranchId,
    Guid SupplierId,
    string SupplierName,
    string OrderNumber,
    long Version,
    string Status,
    string OrderType,
    string Priority,
    DateTimeOffset IssuedAt,
    DateOnly? EstimatedDeliveryDate,
    Guid BuyerId,
    string BuyerName,
    Guid? CostCenterId,
    string? PaymentCondition,
    string? ExternalReference,
    decimal SubtotalAmount,
    decimal ItemsDiscountAmount,
    decimal GeneralDiscountAmount,
    decimal FreightAmount,
    decimal InsuranceAmount,
    decimal OtherExpensesAmount,
    decimal EstimatedTaxesAmount,
    decimal TotalAmount,
    string? InternalNotes,
    string? SupplierNotes,
    string? RejectionReason,
    string? CancellationReason,
    string? CorrectionNotes,
    string? OrderSnapshotHash,
    Guid? ApprovalCycleId,
    List<PurchaseOrderItemDto> Items
);

public record PurchaseOrderItemDto(
    Guid Id,
    Guid? ProductId,
    string? ProductName,
    Guid? ProductVariantId,
    string? SupplierProductCode,
    string UnitOfMeasure,
    string Description,
    decimal QuantityOrdered,
    decimal QuantityReceived,
    decimal QuantityCanceled,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    decimal TotalCost,
    string? ItemNotes
);
