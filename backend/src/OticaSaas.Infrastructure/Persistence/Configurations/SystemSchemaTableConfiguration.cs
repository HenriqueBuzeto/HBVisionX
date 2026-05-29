using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SystemSchemaTableConfiguration : IEntityTypeConfiguration<SystemSchemaTable>
{
    public void Configure(EntityTypeBuilder<SystemSchemaTable> builder)
    {
        builder.ToTable("system_schema_tables");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0);

        builder.Property(x => x.Active)
            .HasDefaultValue(true);

        builder.HasIndex(x => x.Name)
            .HasDatabaseName("ux_system_schema_tables_name")
            .IsUnique();
    }
}
