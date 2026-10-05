using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationDryRunService : IMigrationDryRunService
{
    private readonly AppDbContext _dbContext;
    private readonly IMigrationStateMachine _stateMachine;
    private readonly IMigrationRecordValidator _recordValidator;
    private readonly IMigrationQuarantineService _quarantineService;

    public MigrationDryRunService(
        AppDbContext dbContext,
        IMigrationStateMachine stateMachine,
        IMigrationRecordValidator recordValidator,
        IMigrationQuarantineService quarantineService)
    {
        _dbContext = dbContext;
        _stateMachine = stateMachine;
        _recordValidator = recordValidator;
        _quarantineService = quarantineService;
    }

    public async Task<MigrationDryRunResult> ExecuteAsync(Guid migrationJobId, MigrationDryRunContext context, CancellationToken cancellationToken)
    {
        var job = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(j => j.Id == migrationJobId && j.TenantId == context.TenantId, cancellationToken);

        if (job == null)
        {
            throw new ArgumentException("Job de migração não encontrado para este Tenant.");
        }

        // Transition to DryRunRunning
        var transitionContext = new MigrationTransitionContext(context.TenantId, context.UserId, "StartDryRun", "Iniciando execução do Dry Run.");
        var transitionResult = await _stateMachine.TransitionAsync(migrationJobId, MigrationJobState.DryRunRunning, transitionContext, cancellationToken);
        if (!transitionResult.Success)
        {
            return new MigrationDryRunResult(false, 0, 0, 0, $"Falha ao transicionar Job para DryRunRunning: {transitionResult.Message}");
        }

        // Read staging rows
        var rows = await _dbContext.MigrationStagingRows
            .Include(r => r.MigrationStagingBatch)
            .ThenInclude(b => b.MigrationTableMapping)
            .Where(r => (r.MigrationJobId == migrationJobId || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationJobId == migrationJobId)) && r.TenantId == context.TenantId)
            .ToListAsync(cancellationToken);

        int validCount = 0;
        int quarantinedCount = 0;
        Guid dryRunId = Guid.NewGuid();

        foreach (var row in rows)
        {
            var dict = new Dictionary<string, object?>();
            
            var sourceTable = row.MigrationStagingBatch?.MigrationTableMapping?.SourceTableName ?? "unknown";
            string sourcePk = "unknown";
            if (row.Raw.RootElement.TryGetProperty("id", out var idProp))
            {
                sourcePk = idProp.GetString() ?? "unknown";
            }
            else if (row.Raw.RootElement.TryGetProperty("Id", out var idProp2))
            {
                sourcePk = idProp2.GetString() ?? "unknown";
            }

            // Try to map properties from raw payload
            dict["id"] = sourcePk;

            var rec = new TransformedMigrationRecord(sourceTable, sourcePk, dict);
            var targetDef = new TargetEntityDefinition(sourceTable, new List<string> { "id" });

            var valResult = _recordValidator.Validate(rec, targetDef);
            if (!valResult.IsValid)
            {
                quarantinedCount++;
                var entry = new MigrationQuarantineEntry(
                    TenantId: context.TenantId,
                    BranchId: context.TargetBranchId,
                    MigrationJobId: migrationJobId,
                    DryRunId: dryRunId,
                    BatchId: row.MigrationStagingBatchId,
                    SourceTable: sourceTable,
                    SourcePrimaryKey: sourcePk,
                    TargetEntity: sourceTable,
                    TargetField: "id",
                    OriginalValueMasked: "MaskedVal",
                    TransformedValueMasked: "MaskedVal",
                    ErrorCode: "MISSING_REQUIRED_FIELD",
                    ErrorMessage: valResult.Errors.FirstOrDefault() ?? "Erro de validação.",
                    Severity: "error",
                    SuggestedAction: "Preencher campo obrigatório na origem ou configurar valor padrão."
                );

                await _quarantineService.QuarantineAsync(entry, cancellationToken);
            }
            else
            {
                validCount++;
            }
        }

        // Transition job state based on results
        var endState = quarantinedCount > 0 ? MigrationJobState.DryRunCompletedWithIssues : MigrationJobState.ReadyForApproval;
        var endContext = new MigrationTransitionContext(context.TenantId, context.UserId, "FinishDryRun", $"Dry Run concluído. Válidos: {validCount}, Quarentena: {quarantinedCount}.");
        await _stateMachine.TransitionAsync(migrationJobId, endState, endContext, cancellationToken);

        return new MigrationDryRunResult(
            Success: true,
            ValidRecordsCount: validCount,
            QuarantinedRecordsCount: quarantinedCount,
            DuplicateRecordsCount: 0,
            SummaryReport: $"Relatório de Simulação (Dry Run): {validCount} registros válidos, {quarantinedCount} registros enviados para quarentena."
        );
    }
}
