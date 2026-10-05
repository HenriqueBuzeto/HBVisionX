using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationStagingRowConfiguration : IEntityTypeConfiguration<MigrationStagingRow>
{
    public void Configure(EntityTypeBuilder<MigrationStagingRow> builder)
    {
        builder.ToTable("migration_staging_rows", t =>
        {
            t.HasCheckConstraint("ck_migration_staging_rows_status", "\"status\" IN ('staged', 'validated', 'invalid', 'imported', 'skipped', 'failed')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationStagingBatchId)
            .IsRequired();

        builder.Property(x => x.RowNumber)
            .IsRequired();

        builder.Property(x => x.Raw)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(x => x.Normalized)
            .HasColumnType("jsonb");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("staged");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.ValidationStatus)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100);

        builder.Property(x => x.ProcessedAt);

        builder.Property(x => x.SourceTable)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(x => x.SourcePrimaryKey)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.HasIndex(x => x.MigrationStagingBatchId)
            .HasDatabaseName("ix_migration_staging_rows_batch_id");

        builder.HasIndex(x => new { x.MigrationStagingBatchId, x.RowNumber })
            .HasDatabaseName("ux_migration_staging_rows_batch_row_number")
            .IsUnique();

        builder.HasOne(x => x.MigrationStagingBatch)
            .WithMany(x => x.Rows)
            .HasForeignKey(x => x.MigrationStagingBatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
