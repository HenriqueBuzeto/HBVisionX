using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Quotes;

public record CreateQuoteDto(
    Guid? CustomerId,
    string? ProspectName,
    string? ProspectContact,
    Guid SellerId,
    DateTimeOffset? ValidUntil,
    string? PaymentTerms,
    string? ExternalObservation,
    List<CreateQuoteItemDto> Items
);

public record CreateQuoteItemDto(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal Quantity
);
