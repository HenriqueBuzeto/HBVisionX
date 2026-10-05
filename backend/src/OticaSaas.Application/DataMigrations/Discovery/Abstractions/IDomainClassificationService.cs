using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Discovery.Abstractions;

public record TableClassification(
    string TableName,
    string SuggestedDomain, // e.g. "Products", "Customers", "Sales", "Finance", "Unknown"
    string SuggestedEntity, // e.g. "CanonicalProduct", "CanonicalCustomer", etc.
    string SuggestedRole,   // e.g. "MasterEntity", "ReferenceEntity", "Balance", "Transaction", "AssociativeTable"
    decimal Confidence,
    List<string> Evidences,
    string ApprovalStatus); // "Pending", "Approved", "Rejected"

public interface IDomainClassificationService
{
    Task<List<TableClassification>> ClassifyTablesAsync(
        SchemaKnowledgeGraph graph,
        CancellationToken cancellationToken);
}
