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

public sealed class MigrationMappingService : IMigrationMappingService
{
    private readonly AppDbContext _dbContext;
    private readonly IPlanHasher _planHasher;
    private readonly IMigrationStateMachine _stateMachine;

    public MigrationMappingService(
        AppDbContext dbContext,
        IPlanHasher planHasher,
        IMigrationStateMachine stateMachine)
    {
        _dbContext = dbContext;
        _planHasher = planHasher;
        _stateMachine = stateMachine;
    }

    public async Task SaveManualMappingsAsync(
        Guid jobId,
        Guid tenantId,
        Guid userId,
        List<TableMappingSaveRequest> mappings,
        CancellationToken cancellationToken)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var job = await _dbContext.MigrationJobs
                .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId, cancellationToken);

            if (job == null)
            {
                throw new ArgumentException("Job de migração não encontrado para este Tenant.");
            }

            // 1. Calculate Old Hash from existing mappings in DB
            var existingTableMappings = await _dbContext.MigrationTableMappings
                .Include(m => m.ColumnMappings)
                .Where(m => m.MigrationJobId == jobId && m.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var oldCanonicalTables = existingTableMappings.Select(t => new CanonicalTablePlan(
                SourceTable: t.SourceTableName,
                TargetTable: t.TargetTableName,
                Columns: t.ColumnMappings.Select(c => new CanonicalColumnPlan(
                    SourceColumn: c.SourceColumnName,
                    TargetColumn: c.TargetColumnName,
                    TransformationRule: c.TransformationRule
                )).ToList()
            )).ToList();

            var oldCanonicalPlan = new CanonicalMigrationPlan(
                MigrationJobId: jobId,
                TargetTenantId: tenantId,
                TargetBranchId: job.TargetBranchId,
                PlanHashAlgorithm: "SHA-256",
                CanonicalizationVersion: "1",
                SchemaVersion: "1",
                Tables: oldCanonicalTables
            );
            string oldHash = _planHasher.GeneratePlanHash(oldCanonicalPlan);

            // 2. Calculate New Hash from mapping save request
            var newCanonicalTables = mappings.Select(t => new CanonicalTablePlan(
                SourceTable: t.SourceTableName,
                TargetTable: t.TargetTableName,
                Columns: t.Columns.Select(c => new CanonicalColumnPlan(
                    SourceColumn: c.SourceColumnName,
                    TargetColumn: c.TargetColumnName,
                    TransformationRule: c.TransformationRule
                )).ToList()
            )).ToList();

            var newCanonicalPlan = new CanonicalMigrationPlan(
                MigrationJobId: jobId,
                TargetTenantId: tenantId,
                TargetBranchId: job.TargetBranchId,
                PlanHashAlgorithm: "SHA-256",
                CanonicalizationVersion: "1",
                SchemaVersion: "1",
                Tables: newCanonicalTables
            );
            string newHash = _planHasher.GeneratePlanHash(newCanonicalPlan);

            // 3. If hash changed and job is Approved, transition to ManualReview and write Invalidation record
            if (oldHash != newHash && job.Status == MigrationJobState.Approved.ToString())
            {
                // Invalidate logically by writing an invalidation event record (no physical deletes)
                var invalidation = new MigrationApprovalInvalidation
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    MigrationJobId = jobId,
                    PreviousPlanHash = oldHash,
                    NewPlanHash = newHash,
                    Reason = "Aprovações invalidadas automaticamente devido a alteração estrutural do plano de mapeamento.",
                    InvalidatedByUserId = userId,
                    InvalidatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.MigrationApprovalInvalidations.Add(invalidation);

                // State transition via central state machine
                var transitionContext = new MigrationTransitionContext(
                    TenantId: tenantId,
                    UserId: userId,
                    Trigger: "PlanChanged",
                    Reason: $"PlanHash alterado de {oldHash} para {newHash}."
                );

                var transitionResult = await _stateMachine.TransitionAsync(jobId, MigrationJobState.ManualReview, transitionContext, cancellationToken);
                if (!transitionResult.Success)
                {
                    throw new InvalidOperationException($"Falha ao transicionar o Job: {transitionResult.Message}");
                }
            }

            // 4. Update the mappings in DB (sincronização versionada/soft mappings replacement)
            if (existingTableMappings.Count > 0)
            {
                _dbContext.MigrationTableMappings.RemoveRange(existingTableMappings);
            }

            foreach (var tableReq in mappings)
            {
                var tableMapping = new MigrationTableMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    MigrationJobId = jobId,
                    SourceTableName = tableReq.SourceTableName,
                    TargetTableName = tableReq.TargetTableName,
                    Status = tableReq.Status,
                    Confidence = 1.0,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedByUserId = userId
                };

                foreach (var colReq in tableReq.Columns)
                {
                    var colMapping = new MigrationColumnMapping
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        MigrationTableMappingId = tableMapping.Id,
                        SourceColumnName = colReq.SourceColumnName,
                        TargetColumnName = colReq.TargetColumnName,
                        Status = colReq.Status,
                        Confidence = 1.0,
                        TransformationRule = colReq.TransformationRule ?? string.Empty
                    };
                    tableMapping.ColumnMappings.Add(colMapping);
                }

                _dbContext.MigrationTableMappings.Add(tableMapping);
            }

            // 5. Audit the save operation
            var changeAudit = new MigrationAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = jobId,
                EventName = "mapping_saved_manually",
                Description = $"Mapeamento salvo manualmente. PlanHash: {newHash}.",
                PerformedByUserId = userId,
                PerformedAt = DateTimeOffset.UtcNow,
                DetailsJson = $"{{\"planHash\":\"{newHash}\"}}"
            };
            _dbContext.MigrationAuditEvents.Add(changeAudit);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
