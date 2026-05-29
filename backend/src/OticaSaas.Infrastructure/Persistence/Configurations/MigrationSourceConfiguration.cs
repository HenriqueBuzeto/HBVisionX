using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationSourceConfiguration : IEntityTypeConfiguration<MigrationSource>
{
    public void Configure(EntityTypeBuilder<MigrationSource> builder)
    {
        builder.ToTable("migration_sources", t =>
        {
            t.HasCheckConstraint("ck_migration_sources_source_type", "\"source_type\" IN ('csv', 'xlsx', 'postgres')");
            t.HasCheckConstraint("ck_migration_sources_status", "\"status\" IN ('registered', 'uploaded', 'discovered', 'failed')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.SourceType)
            .IsRequired()
            .HasDefaultValue("csv");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("registered");

        builder.Property(x => x.ConnectionInfo)
            .HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.MigrationJobId)
            .HasDatabaseName("ix_migration_sources_migration_job_id");

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
