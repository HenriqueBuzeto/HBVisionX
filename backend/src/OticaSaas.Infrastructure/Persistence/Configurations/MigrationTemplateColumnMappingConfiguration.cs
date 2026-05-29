using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationTemplateColumnMappingConfiguration : IEntityTypeConfiguration<MigrationTemplateColumnMapping>
{
    public void Configure(EntityTypeBuilder<MigrationTemplateColumnMapping> builder)
    {
        builder.ToTable("migration_template_column_mappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SourceTableName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.TargetTableName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.SourceColumnName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.TargetColumnPath)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.MigrationTemplateId, x.SourceTableName, x.TargetTableName, x.SourceColumnName, x.TargetColumnPath })
            .IsUnique()
            .HasDatabaseName("ux_migration_template_column_mappings_template_table_source_target");
    }
}
