using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationColumnMappingConfiguration : IEntityTypeConfiguration<MigrationColumnMapping>
{
    public void Configure(EntityTypeBuilder<MigrationColumnMapping> builder)
    {
        builder.ToTable("migration_column_mappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationTableMappingId)
            .IsRequired();

        builder.Property(x => x.SourceColumnName)
            .IsRequired();

        builder.Property(x => x.TargetColumnName)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("suggested");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.TransformationRule)
            .HasColumnType("varchar(500)")
            .HasMaxLength(500);
    }
}
