using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationStagingBatchConfiguration : IEntityTypeConfiguration<MigrationStagingBatch>
{
    public void Configure(EntityTypeBuilder<MigrationStagingBatch> builder)
    {
        builder.ToTable("migration_staging_batches", t =>
        {
            t.HasCheckConstraint("ck_migration_staging_batches_status", "\"status\" IN ('created', 'staging', 'completed', 'failed')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.MigrationTableMappingId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("created");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.HasIndex(x => x.MigrationJobId)
            .HasDatabaseName("ix_migration_staging_batches_job_id");

        builder.HasIndex(x => x.MigrationTableMappingId)
            .HasDatabaseName("ix_migration_staging_batches_table_mapping_id");

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationTableMapping)
            .WithMany()
            .HasForeignKey(x => x.MigrationTableMappingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
