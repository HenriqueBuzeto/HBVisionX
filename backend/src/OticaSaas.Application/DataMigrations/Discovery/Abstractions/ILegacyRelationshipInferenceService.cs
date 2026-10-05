using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Discovery.Abstractions;

public record InferredRelationship(
    string SourceTable,
    string SourceColumn,
    string TargetTable,
    string TargetColumn,
    string RelationshipType, // "PhysicalForeignKey", "InferredRelationship"
    decimal Confidence,
    List<string> Evidences,
    string Cardinality, // "one-to-one", "many-to-one", "one-to-many"
    double CoveragePercentage);

public interface ILegacyRelationshipInferenceService
{
    Task<List<InferredRelationship>> InferRelationshipsAsync(
        string connectionString,
        List<DiscoveredTable> tables,
        Dictionary<string, List<ColumnProfile>> profiles,
        CancellationToken cancellationToken);
}
