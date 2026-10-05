using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record DependencyNode(
    string TableName,
    List<string> Dependencies);

public record DependencyGraph(
    List<DependencyNode> Nodes);

public record DependencyValidationResult(
    bool HasCycle,
    List<string> CyclePath,
    string? ErrorMessage);

public record MigrationExecutionStage(
    int StageNumber,
    List<string> TableNames);

public interface IMigrationDependencyGraphService
{
    DependencyGraph Build(List<CanonicalTablePlan> tables);

    DependencyValidationResult Validate(DependencyGraph graph);

    List<MigrationExecutionStage> GetExecutionOrder(DependencyGraph graph);
}
