using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;

namespace OticaSaas.Application.DataMigrations.Product.Mapping;

public sealed class ProductCanonicalMapper : IProductCanonicalMapper
{
    public DateTime CutoffDateTime { get; set; } = new(2026, 6, 30, 23, 59, 59, DateTimeKind.Utc);

    public Task<CanonicalProduct> MapToCanonicalAsync(
        RawProductDatasetRow row,
        CancellationToken cancellationToken)
    {
        var raw = row.RawFields;

        string name = raw.TryGetValue("descricao", out var descVal) && descVal != null 
            ? descVal.ToString()! 
            : $"Produto Legado {row.ProductPrimaryKey}";

        string? sku = raw.TryGetValue("referencia1", out var refVal) && refVal != null ? refVal.ToString() : null;
        if (string.IsNullOrWhiteSpace(sku))
        {
            sku = $"MIG-PROD-tab_produtos_audit-{row.ProductPrimaryKey}";
        }
        if (sku.Length > 100)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] hashBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sku));
            string shortHash = Convert.ToHexString(hashBytes)[..12].ToLowerInvariant();
            sku = $"MIG-PRD-{shortHash}";
        }

        string? ean = raw.TryGetValue("codigo_barras", out var barVal) && barVal != null ? barVal.ToString() : null;
        if (!string.IsNullOrWhiteSpace(ean))
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(ean, @"^\d{8}$|^\d{13}$"))
            {
                ean = null;
            }
        }

        decimal? price = raw.TryGetValue("valor_venda", out var pvVal) && pvVal != null ? Convert.ToDecimal(pvVal) : null;
        decimal? cost = raw.TryGetValue("valor_compra", out var pcVal) && pcVal != null ? Convert.ToDecimal(pcVal) : null;

        return Task.FromResult(new CanonicalProduct
        {
            SourceSystem = "LegacyBackup",
            SourcePrimaryKey = row.ProductPrimaryKey,
            Sku = sku,
            Ean = ean,
            Name = name,
            SalePrice = price,
            CostPrice = cost,
            ProductType = "accessory",
            StockControlled = true
        });
    }

    public async Task<CanonicalProductAggregate> MapToAggregateAsync(
        RawProductDatasetRow row,
        CancellationToken cancellationToken)
    {
        var baseProduct = await MapToCanonicalAsync(row, cancellationToken);
        var raw = row.RawFields;

        // 1. Map Prices & Costs
        var prices = new List<CanonicalProductPrice>();
        if (baseProduct.SalePrice.HasValue)
        {
            prices.Add(new CanonicalProductPrice
            {
                PriceType = "standard",
                Amount = baseProduct.SalePrice.Value
            });
        }

        var costs = new List<CanonicalProductCost>();
        if (baseProduct.CostPrice.HasValue)
        {
            costs.Add(new CanonicalProductCost
            {
                Amount = baseProduct.CostPrice.Value
            });
        }

        // 2. Map Variants
        var variants = new List<CanonicalProductVariant>();
        foreach (var v in row.RawVariants)
        {
            string vCode = v.TryGetValue("codigo", out var vcVal) && vcVal != null ? vcVal.ToString()! : Guid.NewGuid().ToString();
            string? vSku = v.TryGetValue("sku", out var vsVal) && vsVal != null ? vsVal.ToString() : null;
            string? vBarcode = v.TryGetValue("codigo_barras", out var vbVal) && vbVal != null ? vbVal.ToString() : null;
            string? vColor = v.TryGetValue("codigo_cor", out var vcoVal) && vcoVal != null ? vcoVal.ToString() : null;
            string? vSize = v.TryGetValue("codigo_tamanho", out var vsiVal) && vsiVal != null ? vsiVal.ToString() : null;

            variants.Add(new CanonicalProductVariant
            {
                SourcePrimaryKey = vCode,
                Sku = vSku,
                Barcode = vBarcode,
                Color = vColor,
                Size = vSize,
                Price = baseProduct.SalePrice,
                Cost = baseProduct.CostPrice
            });
        }

        // 3. Map Lots
        var lots = new List<CanonicalProductLot>();
        foreach (var l in row.RawLots)
        {
            string lCode = l.TryGetValue("pk", out var lkVal) && lkVal != null ? lkVal.ToString()! : Guid.NewGuid().ToString();
            string lotNum = l.TryGetValue("lote", out var loVal) && loVal != null ? loVal.ToString()! : "MIG-UNKNOWN";
            decimal qty = l.TryGetValue("qtd", out var qVal) && qVal != null ? Convert.ToDecimal(qVal) : 0m;

            lots.Add(new CanonicalProductLot
            {
                SourcePrimaryKey = lCode,
                LotNumber = lotNum,
                Quantity = qty
            });
        }

        // 4. Map Stock Movements (Only post-cutoff movements with valid dates)
        var movements = new List<CanonicalInventoryMovement>();
        foreach (var m in row.RawStockMovements)
        {
            string mCode = m.TryGetValue("lancamento", out var mlVal) && mlVal != null ? mlVal.ToString()! : Guid.NewGuid().ToString();
            decimal qtyBefore = m.TryGetValue("qtd_antiga", out var qaVal) && qaVal != null ? Convert.ToDecimal(qaVal) : 0m;
            decimal qtyNew = m.TryGetValue("qtd_nova", out var qnVal) && qnVal != null ? Convert.ToDecimal(qnVal) : 0m;
            
            DateTime? mDate = null;
            if (m.TryGetValue("data", out var dVal) && dVal != null && DateTime.TryParse(dVal.ToString(), out var parsedDate))
            {
                mDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
            }

            // Skip movements without valid date or pre-cutoff
            if (!mDate.HasValue || mDate.Value <= CutoffDateTime) continue;

            movements.Add(new CanonicalInventoryMovement
            {
                SourcePrimaryKey = mCode,
                MovementDate = mDate.Value,
                QuantityBefore = qtyBefore,
                QuantityNew = qnVal != null ? Convert.ToDecimal(qnVal) : 0m,
                MovementType = qtyNew >= qtyBefore ? "E" : "S",
                Reason = m.TryGetValue("motivo", out var motVal) ? motVal?.ToString() : null
            });
        }

        // 5. Map Optical Attributes
        var optical = new CanonicalProductOpticalAttributes
        {
            Model = raw.TryGetValue("modelo", out var modVal) ? modVal?.ToString() : null,
            Caliber = raw.TryGetValue("calibre", out var calVal) ? calVal?.ToString() : null,
            FrameColor = raw.TryGetValue("cor", out var corVal) ? corVal?.ToString() : null,
            Gender = raw.TryGetValue("genero", out var genVal) ? genVal?.ToString() : null,
            SubjectToPrescription = raw.TryGetValue("receita", out var recVal) && recVal != null && recVal.ToString()!.Contains("sim")
        };

        // 6. Map Unmapped attributes
        var unmapped = new List<CanonicalUnmappedAttribute>();
        foreach (var key in raw.Keys)
        {
            var lowerKey = key.ToLowerInvariant();
            if (lowerKey.Contains("foto") || lowerKey.Contains("imagem") || lowerKey.Contains("etiqueta"))
            {
                unmapped.Add(new CanonicalUnmappedAttribute
                {
                    TableName = "tab_produtos_audit",
                    ColumnName = key,
                    RawValueString = raw[key]?.ToString()
                });
            }
        }

        // 7. Provenance fields
        var provenances = new List<CanonicalFieldProvenance>
        {
            new CanonicalFieldProvenance
            {
                SourceTable = "tab_produtos_audit",
                SourceColumn = "codigo",
                SourcePrimaryKey = row.ProductPrimaryKey,
                TransformationApplied = "Direct"
            }
        };

        return new CanonicalProductAggregate
        {
            Product = baseProduct,
            Variants = variants,
            Prices = prices,
            Costs = costs,
            Lots = lots,
            StockBalances = new List<CanonicalStockBalance>(),
            InventoryMovements = movements,
            OpticalAttributes = optical,
            UnmappedAttributes = unmapped,
            Provenance = provenances
        };
    }
}
