using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public sealed class SalesPromotionPlanHasher : ISalesPromotionPlanHasher
{
    public string GeneratePromotionPlanHash(string approvedBlueprintHash)
    {
        var planMetadata = new Dictionary<string, object>
        {
            { "approved_blueprint_hash", approvedBlueprintHash },
            { "source_type", "Sqlite" },
            { "joins", "venda -> venda_item, venda -> receber, venda -> venda_pagto" },
            { "currency", "BRL" },
            { "decimal_scale", 2 },
            { "rounding_mode", "AwayFromZero" },
            { "tolerance", 0.01 },
            { "stock_authority", "LegacyKardex" },
            { "canonical_model_version", 2 }
        };

        string serialized = JsonSerializer.Serialize(planMetadata);
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(serialized));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
