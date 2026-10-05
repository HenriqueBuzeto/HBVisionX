using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Quotes;

public record QuoteDto(
    Guid Id,
    Guid BranchId,
    int QuoteNumber,
    string PersistedStatus,
    string EffectiveStatus,
    int Version,
    Guid? CustomerId,
    string? CustomerName,
    string? ProspectName,
    string? ProspectContact,
    Guid SellerId,
    string? SellerName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ValidUntil,
    string? PaymentTerms,
    string? ExternalObservation,
    string? InternalObservation,
    decimal SubtotalAmount,
    decimal TotalAmount,
    List<QuoteItemDto> Items
);

public record QuoteItemDto(
    Guid Id,
    Guid ProductId,
    Guid? ProductVariantId,
    string SkuSnapshot,
    string ProductNameSnapshot,
    string? VariantNameSnapshot,
    decimal Quantity,
    decimal UnitPriceSnapshot,
    decimal LineTotal
);
