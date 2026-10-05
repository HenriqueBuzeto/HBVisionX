using System;
using System.Collections.Generic;
using System.Linq;
using OticaSaas.Application.DataMigrations.Abstractions;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationDependencyGraphService : IMigrationDependencyGraphService
{
    private static readonly Dictionary<string, List<string>> ImplicitDependencies = new(StringComparer.OrdinalIgnoreCase)
    {
        { "sales", new List<string> { "customers" } },
        { "sale_items", new List<string> { "sales", "products" } },
        { "payments", new List<string> { "sales" } },
        { "financial_receivables", new List<string> { "sales" } }
    };

    public DependencyGraph Build(List<CanonicalTablePlan> tables)
    {
        var nodes = new List<DependencyNode>();

        foreach (var t in tables)
        {
            var deps = new List<string>();

            // Check if there are implicit relationships based on name
            if (ImplicitDependencies.TryGetValue(t.TargetTable, out var predefinedDeps))
            {
                // Only depend on tables that are present in the current plan
                foreach (var d in predefinedDeps)
                {
                    if (tables.Any(tbl => string.Equals(tbl.TargetTable, d, StringComparison.OrdinalIgnoreCase)))
                    {
                        deps.Add(d);
                    }
                }
            }

            nodes.Add(new DependencyNode(t.TargetTable, deps));
        }

        return new DependencyGraph(nodes);
    }

    public DependencyValidationResult Validate(DependencyGraph graph)
    {
        var visited = new Dictionary<string, int>(); // 0 = unvisited, 1 = visiting, 2 = visited
        foreach (var node in graph.Nodes)
        {
            visited[node.TableName] = 0;
        }

        var path = new List<string>();

        foreach (var node in graph.Nodes)
        {
            if (visited[node.TableName] == 0)
            {
                if (HasCycleDfs(node.TableName, graph, visited, path))
                {
                    return new DependencyValidationResult(true, path, "Ciclo detectado na árvore de dependências das tabelas.");
                }
            }
        }

        return new DependencyValidationResult(false, new List<string>(), null);
    }

    private bool HasCycleDfs(string current, DependencyGraph graph, Dictionary<string, int> visited, List<string> path)
    {
        visited[current] = 1;
        path.Add(current);

        var node = graph.Nodes.FirstOrDefault(n => string.Equals(n.TableName, current, StringComparison.OrdinalIgnoreCase));
        if (node != null)
        {
            foreach (var dep in node.Dependencies)
            {
                if (!visited.ContainsKey(dep)) continue;

                if (visited[dep] == 1)
                {
                    path.Add(dep);
                    return true;
                }
                if (visited[dep] == 0)
                {
                    if (HasCycleDfs(dep, graph, visited, path))
                    {
                        return true;
                    }
                }
            }
        }

        visited[current] = 2;
        path.Remove(current);
        return false;
    }

    public List<MigrationExecutionStage> GetExecutionOrder(DependencyGraph graph)
    {
        var stages = new List<MigrationExecutionStage>();
        var remainingNodes = graph.Nodes.ToDictionary(n => n.TableName, n => new HashSet<string>(n.Dependencies, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);

        int stageNum = 1;

        while (remainingNodes.Count > 0)
        {
            // Find all tables that have no remaining dependencies
            var independentTables = remainingNodes
                .Where(kvp => kvp.Value.Count == 0)
                .Select(kvp => kvp.Key)
                .ToList();

            if (independentTables.Count == 0)
            {
                // Cycle or missing dependency fallback
                independentTables = remainingNodes.Keys.ToList();
            }

            stages.Add(new MigrationExecutionStage(stageNum++, independentTables));

            // Remove these tables from the graph and dependencies of remaining tables
            foreach (var t in independentTables)
            {
                remainingNodes.Remove(t);
            }

            foreach (var kvp in remainingNodes)
            {
                kvp.Value.RemoveWhere(d => independentTables.Contains(d, StringComparer.OrdinalIgnoreCase));
            }
        }

        return stages;
    }
}
