using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationErrorConfiguration : IEntityTypeConfiguration<MigrationError>
{
    public void Configure(EntityTypeBuilder<MigrationError> builder)
    {
        builder.ToTable("migration_errors", t =>
        {
            t.HasCheckConstraint("ck_migration_errors_severity", "\"severity\" IN ('error', 'warning')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.Stage)
            .IsRequired();

        builder.Property(x => x.Severity)
            .IsRequired()
            .HasDefaultValue("error");

        builder.Property(x => x.Code)
            .IsRequired();

        builder.Property(x => x.Message)
            .IsRequired();

        builder.Property(x => x.OccurredAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.Payload)
            .HasColumnType("jsonb");

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId })
            .HasDatabaseName("ix_migration_errors_tenant_job");

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationStagingRow)
            .WithMany()
            .HasForeignKey(x => x.MigrationStagingRowId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MigrationSourceTable)
            .WithMany()
            .HasForeignKey(x => x.MigrationSourceTableId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
