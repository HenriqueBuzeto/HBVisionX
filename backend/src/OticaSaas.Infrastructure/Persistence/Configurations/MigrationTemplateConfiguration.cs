using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationTemplateConfiguration : IEntityTypeConfiguration<MigrationTemplate>
{
    public void Configure(EntityTypeBuilder<MigrationTemplate> builder)
    {
        builder.ToTable("migration_templates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.SourceSystemName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.SourceSystemName)
            .HasDatabaseName("ix_migration_templates_source_system_name");

        builder.HasMany(x => x.TableMappings)
            .WithOne(x => x.MigrationTemplate)
            .HasForeignKey(x => x.MigrationTemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.ColumnMappings)
            .WithOne(x => x.MigrationTemplate)
            .HasForeignKey(x => x.MigrationTemplateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
