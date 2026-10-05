using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Quotes;

public record UpdateQuoteDto(
    int Version,
    Guid? CustomerId,
    string? ProspectName,
    string? ProspectContact,
    Guid SellerId,
    DateTimeOffset? ValidUntil,
    string? PaymentTerms,
    string? ExternalObservation,
    List<CreateQuoteItemDto> Items
);
