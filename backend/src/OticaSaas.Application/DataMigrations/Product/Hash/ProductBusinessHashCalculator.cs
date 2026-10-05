using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OticaSaas.Application.DataMigrations.Product.Hash;

public record ProductBusinessHashSnapshot(
    int Version,
    string Name,
    string? Sku,
    string? Description,
    decimal? Price,
    decimal? Cost,
    string? BrandId,
    string? CategoryId,
    string? CollectionId,
    string ProductType,
    bool StockControl,
    bool IsActive,
    string? Attributes,
    List<VariantBusinessHashSnapshot> Variants);

public record VariantBusinessHashSnapshot(
    string SourceIdentity,
    string Sku,
    string? Ean,
    string? Color,
    string? Size,
    string? Attributes,
    bool IsActive);

public interface IProductBusinessHashCalculator
{
    string Calculate(ProductBusinessHashSnapshot snapshot);
}

public sealed class ProductBusinessHashCalculator : IProductBusinessHashCalculator
{
    public string Calculate(ProductBusinessHashSnapshot snapshot)
    {
        // 1. Normalize values
        var canonicalDict = new Dictionary<string, object?>
        {
            { "version", snapshot.Version },
            { "name", snapshot.Name.Trim() },
            { "sku", snapshot.Sku?.Trim() },
            { "description", snapshot.Description?.Trim() },
            { "price", snapshot.Price?.ToString("F4", CultureInfo.InvariantCulture) },
            { "cost", snapshot.Cost?.ToString("F4", CultureInfo.InvariantCulture) },
            { "brand_id", snapshot.BrandId?.Trim().ToLowerInvariant() },
            { "category_id", snapshot.CategoryId?.Trim().ToLowerInvariant() },
            { "collection_id", snapshot.CollectionId?.Trim().ToLowerInvariant() },
            { "product_type", snapshot.ProductType.Trim().ToLowerInvariant() },
            { "stock_control", snapshot.StockControl },
            { "is_active", snapshot.IsActive },
            { "attributes", CanonicalizeJson(snapshot.Attributes) }
        };

        // 2. Sort variants deterministically
        var sortedVariants = snapshot.Variants
            .OrderBy(v => v.SourceIdentity, StringComparer.Ordinal)
            .ThenBy(v => v.Sku, StringComparer.Ordinal)
            .Select(v => new Dictionary<string, object?>
            {
                { "source_identity", v.SourceIdentity.Trim() },
                { "sku", v.Sku.Trim() },
                { "ean", v.Ean?.Trim() },
                { "color", v.Color?.Trim() },
                { "size", v.Size?.Trim() },
                { "attributes", CanonicalizeJson(v.Attributes) },
                { "is_active", v.IsActive }
            })
            .ToList();

        canonicalDict["variants"] = sortedVariants;

        // 3. Serialize to canonical JSON (sorted keys)
        string canonicalJson = SerializeCanonical(canonicalDict);

        // 4. Generate SHA-256
        using var sha = SHA256.Create();
        byte[] hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(canonicalJson));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string? CanonicalizeJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return SerializeJsonElement(doc.RootElement);
        }
        catch
        {
            return json.Trim(); // Fallback to raw trimmed string if invalid JSON
        }
    }

    private static string SerializeJsonElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var sortedProps = element.EnumerateObject()
                    .OrderBy(p => p.Name, StringComparer.Ordinal)
                    .Select(p => $"\"{p.Name}\":{SerializeJsonElement(p.Value)}");
                return $"{{{string.Join(",", sortedProps)}}}";

            case JsonValueKind.Array:
                var items = element.EnumerateArray()
                    .Select(SerializeJsonElement);
                return $"[{string.Join(",", items)}]";

            case JsonValueKind.String:
                return JsonSerializer.Serialize(element.GetString());

            case JsonValueKind.Number:
                return element.GetRawText();

            case JsonValueKind.True:
                return "true";
            case JsonValueKind.False:
                return "false";
            case JsonValueKind.Null:
            default:
                return "null";
        }
    }

    private static string SerializeCanonical(object? obj)
    {
        if (obj == null) return "null";

        if (obj is IDictionary<string, object?> dict)
        {
            var sortedPairs = dict
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => $"\"{p.Key}\":{SerializeCanonical(p.Value)}");
            return $"{{{string.Join(",", sortedPairs)}}}";
        }

        if (obj is System.Collections.IEnumerable list && obj is not string)
        {
            var items = new List<string>();
            foreach (var item in list)
            {
                items.Add(SerializeCanonical(item));
            }
            return $"[{string.Join(",", items)}]";
        }

        if (obj is string str)
        {
            return JsonSerializer.Serialize(str);
        }

        if (obj is bool b)
        {
            return b ? "true" : "false";
        }

        return obj.ToString() ?? "null";
    }
}
