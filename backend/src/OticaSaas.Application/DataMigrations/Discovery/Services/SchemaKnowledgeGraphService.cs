using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Discovery.Services;

public sealed class SchemaKnowledgeGraphService : ISchemaKnowledgeGraphService
{
    private readonly ILegacySchemaDiscoveryService _discoveryService;
    private readonly IColumnProfilingService _profilingService;
    private readonly ILegacyRelationshipInferenceService _inferenceService;

    public SchemaKnowledgeGraphService(
        ILegacySchemaDiscoveryService discoveryService,
        IColumnProfilingService profilingService,
        ILegacyRelationshipInferenceService inferenceService)
    {
        _discoveryService = discoveryService;
        _profilingService = profilingService;
        _inferenceService = inferenceService;
    }

    public async Task<SchemaKnowledgeGraph> BuildGraphAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        // 1. Discover tables and columns
        var tables = await _discoveryService.DiscoverSchemaAsync(connectionString, cancellationToken);

        var nodes = new List<SchemaGraphNode>();
        var profiles = new Dictionary<string, List<ColumnProfile>>();

        // 2. Profile columns for each discovered table
        foreach (var t in tables)
        {
            var colsProfile = await _profilingService.ProfileTableAsync(
                connectionString,
                t.SchemaName,
                t.TableName,
                t.Columns,
                cancellationToken
            );

            profiles[$"{t.SchemaName}.{t.TableName}"] = colsProfile;

            nodes.Add(new SchemaGraphNode(
                TableName: $"{t.SchemaName}.{t.TableName}",
                EstimatedRowCount: t.EstimatedRowCount,
                Columns: t.Columns,
                ColumnProfiles: colsProfile
            ));
        }

        // 3. Infer relationships
        var relationships = await _inferenceService.InferRelationshipsAsync(
            connectionString,
            tables,
            profiles,
            cancellationToken
        );

        var edges = relationships.Select(r => new SchemaGraphEdge(
            SourceTable: r.SourceTable,
            SourceColumn: r.SourceColumn,
            TargetTable: r.TargetTable,
            TargetColumn: r.TargetColumn,
            RelationshipType: r.RelationshipType,
            Confidence: r.Confidence,
            Cardinality: r.Cardinality,
            CoveragePercentage: r.CoveragePercentage
        )).ToList();

        return new SchemaKnowledgeGraph(nodes, edges);
    }
}
