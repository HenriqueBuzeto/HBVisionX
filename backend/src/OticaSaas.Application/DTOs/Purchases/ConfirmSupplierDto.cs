using System;

namespace OticaSaas.Application.DTOs.Purchases;

public record ConfirmSupplierDto(
    long Version,
    DateOnly ConfirmedDeliveryDate,
    string? SupplierContact,
    string? ExternalReference,
    string? Notes
);
