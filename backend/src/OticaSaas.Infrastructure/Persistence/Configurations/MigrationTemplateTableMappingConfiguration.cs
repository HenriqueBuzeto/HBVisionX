using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationTemplateTableMappingConfiguration : IEntityTypeConfiguration<MigrationTemplateTableMapping>
{
    public void Configure(EntityTypeBuilder<MigrationTemplateTableMapping> builder)
    {
        builder.ToTable("migration_template_table_mappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SourceTableName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.TargetTableName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.MigrationTemplateId, x.SourceTableName, x.TargetTableName })
            .IsUnique()
            .HasDatabaseName("ux_migration_template_table_mappings_template_source_target");
    }
}
