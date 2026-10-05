using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationImportedEntityConfiguration : IEntityTypeConfiguration<MigrationImportedEntity>
{
    public void Configure(EntityTypeBuilder<MigrationImportedEntity> builder)
    {
        builder.ToTable("migration_imported_entities");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.EntityType)
            .IsRequired();

        builder.Property(x => x.EntityId)
            .IsRequired();

        builder.Property(x => x.ImportedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.ImportedByUserId)
            .IsRequired();

        builder.HasIndex(x => x.MigrationJobId)
            .HasDatabaseName("ix_migration_imported_entities_job_id");

        builder.HasIndex(x => new { x.MigrationJobId, x.EntityType, x.EntityId })
            .HasDatabaseName("ux_migration_imported_entities_job_entity")
            .IsUnique();

        builder.HasIndex(x => x.MigrationStagingRowId)
            .HasDatabaseName("ix_migration_imported_entities_staging_row_id");

        builder.Property(x => x.ImportedHash)
            .HasColumnType("text");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.SourceTableName)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(x => x.SourcePrimaryKey)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(x => x.TargetTableName)
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_migration_imported_entities_tenant_id");

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationStagingRow)
            .WithMany()
            .HasForeignKey(x => x.MigrationStagingRowId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
