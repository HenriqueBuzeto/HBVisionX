using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationColumnMappingConfiguration : IEntityTypeConfiguration<MigrationColumnMapping>
{
    public void Configure(EntityTypeBuilder<MigrationColumnMapping> builder)
    {
        builder.ToTable("migration_column_mappings", t =>
        {
            t.HasCheckConstraint("ck_migration_column_mappings_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
            t.HasCheckConstraint("ck_migration_column_mappings_status", "\"status\" IN ('suggested', 'confirmed', 'ignored')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationTableMappingId)
            .IsRequired();

        builder.Property(x => x.MigrationSourceColumnId)
            .IsRequired();

        builder.Property(x => x.TargetColumn)
            .IsRequired();

        builder.Property(x => x.Confidence)
            .IsRequired()
            .HasDefaultValue("low");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("suggested");

        builder.HasIndex(x => x.MigrationTableMappingId)
            .HasDatabaseName("ix_migration_column_mappings_table_mapping_id");

        builder.HasIndex(x => x.MigrationSourceColumnId)
            .HasDatabaseName("ix_migration_column_mappings_source_column_id");

        builder.HasIndex(x => new { x.MigrationTableMappingId, x.MigrationSourceColumnId })
            .HasDatabaseName("ux_migration_column_mappings_table_source_column")
            .IsUnique();

        builder.HasOne(x => x.MigrationTableMapping)
            .WithMany(x => x.ColumnMappings)
            .HasForeignKey(x => x.MigrationTableMappingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationSourceColumn)
            .WithMany()
            .HasForeignKey(x => x.MigrationSourceColumnId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
