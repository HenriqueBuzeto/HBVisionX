using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationQuarantineRecordConfiguration : IEntityTypeConfiguration<MigrationQuarantineRecord>
{
    public void Configure(EntityTypeBuilder<MigrationQuarantineRecord> builder)
    {
        builder.ToTable("migration_quarantine_records");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.TargetBranchId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.DryRunId)
            .IsRequired();

        builder.Property(x => x.BatchId)
            .IsRequired();

        builder.Property(x => x.SourceTableName)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.SourcePrimaryKey)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.ErrorCode)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId })
            .HasDatabaseName("ix_migration_quarantine_records_tenant_job");
    }
}
