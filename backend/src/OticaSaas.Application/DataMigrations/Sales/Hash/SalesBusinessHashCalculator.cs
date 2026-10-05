using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Hash;

public sealed class SalesBusinessHashCalculator : ISalesBusinessHashCalculator
{
    public string CalculateBusinessHash(CanonicalSaleAggregate aggregate)
    {
        // 1. Serialize deterministic payload representing the business aggregate
        var payload = new Dictionary<string, object>
        {
            { "sale_number", aggregate.Sale.LegacySaleNumber ?? "" },
            { "status", aggregate.Sale.Status },
            { "total_amount", aggregate.Sale.TotalAmount },
            { "subtotal", aggregate.Sale.SubtotalAmount },
            { "discount", aggregate.Sale.DiscountAmount },
            { "surcharge", aggregate.Sale.SurchargeAmount },
            { "customer", aggregate.Sale.CustomerReference ?? "" },
            { "items", aggregate.Items.OrderBy(i => i.SourcePrimaryKey).Select(i => new {
                i.SourceProductKey,
                i.SourceVariantKey,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal
            }).ToList() },
            { "payments", aggregate.Payments.OrderBy(p => p.SourcePrimaryKey).Select(p => new {
                p.Amount,
                p.PaymentMethod
            }).ToList() },
            { "receivables", aggregate.Receivables.OrderBy(r => r.SourcePrimaryKey).Select(r => new {
                r.InstallmentNumber,
                r.PrincipalAmount,
                r.Status
            }).ToList() }
        };

        string serialized = JsonSerializer.Serialize(payload);
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(serialized));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
