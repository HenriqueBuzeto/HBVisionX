using System;

namespace OticaSaas.Application.DTOs.Quotes;

public record QuoteListDto(
    Guid Id,
    int QuoteNumber,
    string PersistedStatus,
    string EffectiveStatus,
    Guid? CustomerId,
    string? CustomerName,
    string? ProspectName,
    Guid SellerId,
    string? SellerName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ValidUntil,
    decimal TotalAmount
);
