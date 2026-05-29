using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationSourceColumnConfiguration : IEntityTypeConfiguration<MigrationSourceColumn>
{
    public void Configure(EntityTypeBuilder<MigrationSourceColumn> builder)
    {
        builder.ToTable("migration_source_columns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationSourceTableId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.Nullable)
            .HasDefaultValue(true);

        builder.HasIndex(x => x.MigrationSourceTableId)
            .HasDatabaseName("ix_migration_source_columns_table_id");

        builder.HasIndex(x => new { x.MigrationSourceTableId, x.Name })
            .HasDatabaseName("ux_migration_source_columns_table_name")
            .IsUnique();

        builder.HasOne(x => x.MigrationSourceTable)
            .WithMany(x => x.Columns)
            .HasForeignKey(x => x.MigrationSourceTableId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
