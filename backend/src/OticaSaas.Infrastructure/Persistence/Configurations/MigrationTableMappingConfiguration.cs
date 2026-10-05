using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationTableMappingConfiguration : IEntityTypeConfiguration<MigrationTableMapping>
{
    public void Configure(EntityTypeBuilder<MigrationTableMapping> builder)
    {
        builder.ToTable("migration_table_mappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.SourceTableName)
            .IsRequired();

        builder.Property(x => x.TargetTableName)
            .IsRequired();

        builder.Property(x => x.Confidence)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("suggested");

        builder.Property(x => x.RiskLevel)
            .IsRequired()
            .HasDefaultValue("low");

        builder.Property(x => x.TenantId)
            .IsRequired();
    }
}
