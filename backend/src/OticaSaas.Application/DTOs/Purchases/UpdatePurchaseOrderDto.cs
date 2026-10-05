using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public record UpdatePurchaseOrderDto(
    long Version,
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
    List<UpdatePurchaseOrderItemDto> Items,
    List<Guid> RemovedItemIds
);

public record UpdatePurchaseOrderItemDto(
    Guid? Id, // Null if new item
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
