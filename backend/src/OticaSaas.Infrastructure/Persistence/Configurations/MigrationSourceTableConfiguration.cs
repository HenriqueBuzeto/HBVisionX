using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationSourceTableConfiguration : IEntityTypeConfiguration<MigrationSourceTable>
{
    public void Configure(EntityTypeBuilder<MigrationSourceTable> builder)
    {
        builder.ToTable("migration_source_tables", t =>
        {
            t.HasCheckConstraint("ck_migration_source_tables_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationSourceId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.Confidence)
            .IsRequired()
            .HasDefaultValue("low");

        builder.Property(x => x.Selected)
            .HasDefaultValue(false);

        builder.HasIndex(x => x.MigrationSourceId)
            .HasDatabaseName("ix_migration_source_tables_source_id");

        builder.HasIndex(x => new { x.MigrationSourceId, x.Name })
            .HasDatabaseName("ux_migration_source_tables_source_name")
            .IsUnique();

        builder.HasOne(x => x.MigrationSource)
            .WithMany()
            .HasForeignKey(x => x.MigrationSourceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
