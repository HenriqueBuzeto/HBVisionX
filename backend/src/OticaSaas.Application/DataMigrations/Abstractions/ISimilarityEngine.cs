using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record TableSimilaritySuggestion(
    string SourceTableName,
    string TargetTableName,
    decimal FinalScore,
    decimal SemanticAliasScore,
    decimal NameSimilarityScore,
    decimal ColumnStructureScore,
    decimal DataTypeScore,
    decimal SampleValueScore,
    decimal RelationshipScore,
    decimal OpticalDomainScore,
    string ConfidenceModelVersion,
    string Explanation);

public record ColumnSimilaritySuggestion(
    string SourceColumnName,
    string TargetColumnName,
    decimal FinalScore,
    decimal NameSimilarityScore,
    decimal DataTypeScore,
    decimal OpticalDomainScore,
    string Explanation);

public interface ISimilarityEngine
{
    Task<List<TableSimilaritySuggestion>> GetTableSuggestionsAsync(
        string sourceTableName,
        List<string> availableTargetTables,
        CancellationToken cancellationToken);

    Task<List<ColumnSimilaritySuggestion>> GetColumnSuggestionsAsync(
        string sourceColumnName,
        string targetTableName,
        List<string> availableTargetColumns,
        CancellationToken cancellationToken);
}
