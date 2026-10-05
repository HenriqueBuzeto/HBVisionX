using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record CanonicalColumnPlan(
    string SourceColumn,
    string TargetColumn,
    string? TransformationRule);

public record CanonicalTablePlan(
    string SourceTable,
    string TargetTable,
    List<CanonicalColumnPlan> Columns);

public record CanonicalMigrationPlan(
    Guid MigrationJobId,
    Guid TargetTenantId,
    Guid TargetBranchId,
    string PlanHashAlgorithm,
    string CanonicalizationVersion,
    string SchemaVersion,
    List<CanonicalTablePlan> Tables);

public interface IPlanHasher
{
    string GeneratePlanHash(CanonicalMigrationPlan plan);
}
