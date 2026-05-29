using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationTableMappingConfiguration : IEntityTypeConfiguration<MigrationTableMapping>
{
    public void Configure(EntityTypeBuilder<MigrationTableMapping> builder)
    {
        builder.ToTable("migration_table_mappings", t =>
        {
            t.HasCheckConstraint("ck_migration_table_mappings_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
            t.HasCheckConstraint("ck_migration_table_mappings_status", "\"status\" IN ('suggested', 'confirmed', 'ignored')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.MigrationSourceTableId)
            .IsRequired();

        builder.Property(x => x.TargetTable)
            .IsRequired();

        builder.Property(x => x.Confidence)
            .IsRequired()
            .HasDefaultValue("low");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("suggested");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.MigrationJobId)
            .HasDatabaseName("ix_migration_table_mappings_job_id");

        builder.HasIndex(x => x.MigrationSourceTableId)
            .HasDatabaseName("ix_migration_table_mappings_source_table_id");

        builder.HasIndex(x => new { x.MigrationJobId, x.MigrationSourceTableId })
            .HasDatabaseName("ux_migration_table_mappings_job_source_table")
            .IsUnique();

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationSourceTable)
            .WithMany()
            .HasForeignKey(x => x.MigrationSourceTableId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
