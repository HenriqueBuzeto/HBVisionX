using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OticaSaas.Application.DataMigrations.Abstractions;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class PlanHasher : IPlanHasher
{
    public string GeneratePlanHash(CanonicalMigrationPlan plan)
    {
        // 1. Sort tables deterministically (Table names case-insensitive)
        var sortedTables = plan.Tables
            .Select(t => new CanonicalTablePlan(
                SourceTable: t.SourceTable.Trim().ToLowerInvariant(),
                TargetTable: t.TargetTable.Trim().ToLowerInvariant(),
                Columns: t.Columns
                    .Select(c => new CanonicalColumnPlan(
                        SourceColumn: c.SourceColumn.Trim().ToLowerInvariant(),
                        TargetColumn: c.TargetColumn.Trim().ToLowerInvariant(),
                        TransformationRule: c.TransformationRule?.Trim().ToLowerInvariant()
                    ))
                    // 2. Sort columns deterministically
                    .OrderBy(c => c.SourceColumn)
                    .ThenBy(c => c.TargetColumn)
                    .ToList()
            ))
            .OrderBy(t => t.SourceTable)
            .ThenBy(t => t.TargetTable)
            .ToList();

        var canonicalPlan = new CanonicalMigrationPlan(
            MigrationJobId: plan.MigrationJobId,
            TargetTenantId: plan.TargetTenantId,
            TargetBranchId: plan.TargetBranchId,
            PlanHashAlgorithm: "SHA-256",
            CanonicalizationVersion: "1",
            SchemaVersion: "1",
            Tables: sortedTables
        );

        // 3. Deterministic JSON serialization
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        string serializedPlan = JsonSerializer.Serialize(canonicalPlan, jsonOptions);

        // 4. Generate SHA-256 hash
        byte[] inputBytes = Encoding.UTF8.GetBytes(serializedPlan);
        byte[] hashBytes = SHA256.HashData(inputBytes);

        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
