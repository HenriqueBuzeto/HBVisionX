using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Discovery.Abstractions;

public record SchemaGraphNode(
    string TableName,
    long EstimatedRowCount,
    List<DiscoveredColumn> Columns,
    List<ColumnProfile> ColumnProfiles);

public record SchemaGraphEdge(
    string SourceTable,
    string SourceColumn,
    string TargetTable,
    string TargetColumn,
    string RelationshipType,
    decimal Confidence,
    string Cardinality,
    double CoveragePercentage);

public record SchemaKnowledgeGraph(
    List<SchemaGraphNode> Nodes,
    List<SchemaGraphEdge> Edges);

public interface ISchemaKnowledgeGraphService
{
    Task<SchemaKnowledgeGraph> BuildGraphAsync(
        string connectionString,
        CancellationToken cancellationToken);
}
