using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Product.Discovery;

public record ProductDomainBlueprint(
    List<TableClassification> CandidateTables,
    List<SchemaGraphEdge> ProductRelationships,
    List<string> UnmappedAttributes,
    string PlanHash);

public interface IProductDomainGraphFilter
{
    Task<ProductDomainBlueprint> GenerateProductBlueprintAsync(
        SchemaKnowledgeGraph graph,
        List<TableClassification> classifications,
        CancellationToken cancellationToken);
}
