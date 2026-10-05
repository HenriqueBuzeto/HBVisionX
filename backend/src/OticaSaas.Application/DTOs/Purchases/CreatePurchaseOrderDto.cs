using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public record CreatePurchaseOrderDto(
    Guid BranchId,
    Guid SupplierId,
    string OrderType,
    string Priority,
    DateOnly? EstimatedDeliveryDate,
    Guid? CostCenterId,
    string? PaymentCondition,
    string? ExternalReference,
    decimal GeneralDiscountAmount,
    decimal FreightAmount,
    decimal InsuranceAmount,
    decimal OtherExpensesAmount,
    decimal EstimatedTaxesAmount,
    string? InternalNotes,
    string? SupplierNotes,
    List<CreatePurchaseOrderItemDto> Items
);

public record CreatePurchaseOrderItemDto(
    Guid? ProductId,
    Guid? ProductVariantId,
    string? SupplierProductCode,
    string UnitOfMeasure,
    string Description,
    decimal QuantityOrdered,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? ItemNotes
);
