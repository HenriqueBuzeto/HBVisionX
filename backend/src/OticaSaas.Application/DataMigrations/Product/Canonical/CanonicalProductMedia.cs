using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductMedia
{
    public string MediaName { get; init; } = string.Empty;
    public string MediaType { get; init; } = "image"; // image, label
    public byte[]? MediaData { get; init; }
    public string? MediaUrl { get; init; }
}
