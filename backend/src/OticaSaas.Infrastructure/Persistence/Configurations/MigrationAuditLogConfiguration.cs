using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationAuditLogConfiguration : IEntityTypeConfiguration<MigrationAuditLog>
{
    public void Configure(EntityTypeBuilder<MigrationAuditLog> builder)
    {
        builder.ToTable("migration_audit_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.OccurredAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.ActorUserId)
            .IsRequired();

        builder.Property(x => x.Action)
            .IsRequired();

        builder.Property(x => x.Payload)
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.MigrationJobId)
            .HasDatabaseName("ix_migration_audit_logs_job_id");

        builder.HasIndex(x => x.OccurredAt)
            .HasDatabaseName("ix_migration_audit_logs_occurred_at_desc");

        builder.HasOne(x => x.MigrationJob)
            .WithMany()
            .HasForeignKey(x => x.MigrationJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
