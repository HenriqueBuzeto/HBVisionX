using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationJobConfiguration : IEntityTypeConfiguration<MigrationJob>
{
    public void Configure(EntityTypeBuilder<MigrationJob> builder)
    {
        builder.ToTable("migration_jobs", t =>
        {
            t.HasCheckConstraint("ck_migration_jobs_status", "\"status\" IN ('Draft', 'SourceConfigured', 'Inspecting', 'WaitingValidation', 'Mapping', 'ManualReview', 'DryRunRunning', 'DryRunCompletedWithIssues', 'DryRunFailed', 'ReadyForApproval', 'Approved', 'Running', 'Paused', 'CompletedWithWarnings', 'Completed', 'Failed', 'RollbackRequired', 'RollingBack', 'RolledBack', 'CancelledBeforeExecution', 'CancelledAfterRollback', 'CancelledWithConflicts')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.TargetTenantId)
            .IsRequired();

        builder.Property(x => x.TargetBranchId)
            .IsRequired();

        builder.Property(x => x.CreatedByUserId)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasDefaultValue(MigrationJobState.Draft);

        builder.Property(x => x.RollbackAvailable)
            .HasDefaultValue(false);

        builder.Property(x => x.Summary)
            .HasColumnType("jsonb");

        builder.Property(x => x.PlanHash)
            .HasMaxLength(128);

        builder.HasIndex(x => x.TargetTenantId)
            .HasDatabaseName("ix_migration_jobs_target_tenant_id");

        builder.HasIndex(x => new { x.TargetTenantId, x.TargetBranchId })
            .HasDatabaseName("ix_migration_jobs_target_tenant_branch_id");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("ix_migration_jobs_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_migration_jobs_tenant_status");

        builder.HasMany(x => x.StateHistories)
            .WithOne(x => x.MigrationJob)
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
