using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SystemSchemaColumnConfiguration : IEntityTypeConfiguration<SystemSchemaColumn>
{
    public void Configure(EntityTypeBuilder<SystemSchemaColumn> builder)
    {
        builder.ToTable("system_schema_columns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SystemSchemaTableId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.RequiredForImport)
            .HasDefaultValue(false);

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0);

        builder.HasIndex(x => x.SystemSchemaTableId)
            .HasDatabaseName("ix_system_schema_columns_table_id");

        builder.HasIndex(x => new { x.SystemSchemaTableId, x.Name })
            .HasDatabaseName("ux_system_schema_columns_table_name")
            .IsUnique();

        builder.HasOne(x => x.SystemSchemaTable)
            .WithMany(x => x.Columns)
            .HasForeignKey(x => x.SystemSchemaTableId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
