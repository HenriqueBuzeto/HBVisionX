using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Product.Discovery;

public sealed class ProductDomainGraphFilter : IProductDomainGraphFilter
{
    public Task<ProductDomainBlueprint> GenerateProductBlueprintAsync(
        SchemaKnowledgeGraph graph,
        List<TableClassification> classifications,
        CancellationToken cancellationToken)
    {
        // 1. Filter tables classified under Products domain
        var candidateTables = classifications
            .Where(c => c.SuggestedDomain.Equals("Products", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var candidateNames = candidateTables.Select(c => c.TableName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 2. Filter relationships connecting product candidates
        var productRelationships = graph.Edges
            .Where(e => candidateNames.Contains(e.SourceTable) || candidateNames.Contains(e.TargetTable))
            .ToList();

        // 3. Find potentially unmapped columns (optical specifics or attributes not in canonical base)
        var unmappedAttributes = new List<string>();
        var canonicalFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "id", "codigo", "sku", "ean", "nome", "name", "descricao", "description",
            "marca", "brand", "categoria", "category", "colecao", "collection", "preco", "price",
            "custo", "cost", "status", "estoque", "stock", "ncm", "cest"
        };

        foreach (var node in graph.Nodes.Where(n => candidateNames.Contains(n.TableName)))
        {
            foreach (var col in node.Columns)
            {
                var cleanCol = col.ColumnName.ToLowerInvariant().Replace("_", "").Replace("-", "");
                var match = canonicalFields.Any(cf => cf.Equals(col.ColumnName, StringComparison.OrdinalIgnoreCase) || cleanCol.Contains(cf));
                if (!match)
                {
                    unmappedAttributes.Add($"{node.TableName}.{col.ColumnName} ({col.DataType})");
                }
            }
        }

        // 4. Calculate PlanHash
        var hashSource = new
        {
            Tables = candidateTables.OrderBy(t => t.TableName).Select(t => new { t.TableName, t.SuggestedEntity, t.SuggestedRole }),
            Edges = productRelationships.OrderBy(e => e.SourceTable).ThenBy(e => e.SourceColumn).Select(e => new { e.SourceTable, e.SourceColumn, e.TargetTable, e.TargetColumn }),
            Unmapped = unmappedAttributes.OrderBy(a => a)
        };

        var json = JsonSerializer.Serialize(hashSource);
        var bytes = Encoding.UTF8.GetBytes(json);
        var hashBytes = SHA256.HashData(bytes);
        var planHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return Task.FromResult(new ProductDomainBlueprint(
            CandidateTables: candidateTables,
            ProductRelationships: productRelationships,
            UnmappedAttributes: unmappedAttributes,
            PlanHash: planHash
        ));
    }
}
