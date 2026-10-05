using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Abstractions;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class SimilarityEngine : ISimilarityEngine
{
    private static readonly Dictionary<string, string> TableAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        { "cadcliente", "customers" },
        { "clientes", "customers" },
        { "cadprod", "products" },
        { "produtos", "products" },
        { "movvenda", "sales" },
        { "vendas", "sales" },
        { "itvenda", "sale_items" },
        { "receber", "financial_receivables" }
    };

    public Task<List<TableSimilaritySuggestion>> GetTableSuggestionsAsync(
        string sourceTableName,
        List<string> availableTargetTables,
        CancellationToken cancellationToken)
    {
        var suggestions = new List<TableSimilaritySuggestion>();

        foreach (var target in availableTargetTables)
        {
            decimal semanticAliasScore = 0.0m;
            decimal nameSimilarityScore = 0.0m;
            decimal columnStructureScore = 0.5m; // Baseline
            decimal dataTypeScore = 0.5m;
            decimal sampleValueScore = 0.5m;
            decimal relationshipScore = 0.5m;
            decimal opticalDomainScore = 0.0m;

            // 1. Semantic Alias Match
            if (TableAliases.TryGetValue(sourceTableName, out var mappedTarget) &&
                string.Equals(mappedTarget, target, StringComparison.OrdinalIgnoreCase))
            {
                semanticAliasScore = 1.0m;
            }

            // 2. Name Similarity Match
            if (string.Equals(sourceTableName, target, StringComparison.OrdinalIgnoreCase))
            {
                nameSimilarityScore = 1.0m;
            }
            else if (target.Contains(sourceTableName, StringComparison.OrdinalIgnoreCase) ||
                     sourceTableName.Contains(target, StringComparison.OrdinalIgnoreCase))
            {
                nameSimilarityScore = 0.7m;
            }

            // Calculate final composite score
            decimal finalScore = (semanticAliasScore * 0.5m) +
                                 (nameSimilarityScore * 0.2m) +
                                 (columnStructureScore * 0.1m) +
                                 (dataTypeScore * 0.1m) +
                                 (relationshipScore * 0.1m);

            suggestions.Add(new TableSimilaritySuggestion(
                SourceTableName: sourceTableName,
                TargetTableName: target,
                FinalScore: finalScore,
                SemanticAliasScore: semanticAliasScore,
                NameSimilarityScore: nameSimilarityScore,
                ColumnStructureScore: columnStructureScore,
                DataTypeScore: dataTypeScore,
                SampleValueScore: sampleValueScore,
                RelationshipScore: relationshipScore,
                OpticalDomainScore: opticalDomainScore,
                ConfidenceModelVersion: "1.0.0-rules",
                Explanation: $"Mapeamento sugerido baseado em regras determinísticas e verificação de aliases semânticos."
            ));
        }

        var result = suggestions
            .OrderByDescending(s => s.FinalScore)
            .Take(5)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<List<ColumnSimilaritySuggestion>> GetColumnSuggestionsAsync(
        string sourceColumnName,
        string targetTableName,
        List<string> availableTargetColumns,
        CancellationToken cancellationToken)
    {
        var suggestions = new List<ColumnSimilaritySuggestion>();

        foreach (var targetCol in availableTargetColumns)
        {
            decimal nameSimilarityScore = 0.0m;
            decimal dataTypeScore = 0.5m;
            decimal opticalDomainScore = 0.0m;

            if (string.Equals(sourceColumnName, targetCol, StringComparison.OrdinalIgnoreCase))
            {
                nameSimilarityScore = 1.0m;
            }
            else if (targetCol.Contains(sourceColumnName, StringComparison.OrdinalIgnoreCase) ||
                     sourceColumnName.Contains(targetCol, StringComparison.OrdinalIgnoreCase))
            {
                nameSimilarityScore = 0.7m;
            }

            decimal finalScore = (nameSimilarityScore * 0.7m) + (dataTypeScore * 0.3m);

            suggestions.Add(new ColumnSimilaritySuggestion(
                SourceColumnName: sourceColumnName,
                TargetColumnName: targetCol,
                FinalScore: finalScore,
                NameSimilarityScore: nameSimilarityScore,
                DataTypeScore: dataTypeScore,
                OpticalDomainScore: opticalDomainScore,
                Explanation: $"Coluna sugerida baseada em similaridade textual de {nameSimilarityScore:P}."
            ));
        }

        var result = suggestions
            .OrderByDescending(s => s.FinalScore)
            .Take(5)
            .ToList();

        return Task.FromResult(result);
    }
}
