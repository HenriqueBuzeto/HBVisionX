using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class MigrationAuditEventConfiguration : IEntityTypeConfiguration<MigrationAuditEvent>
{
    public void Configure(EntityTypeBuilder<MigrationAuditEvent> builder)
    {
        builder.ToTable("migration_audit_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.MigrationJobId)
            .IsRequired();

        builder.Property(x => x.EventName)
            .IsRequired();

        builder.Property(x => x.PerformedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.MigrationJobId })
            .HasDatabaseName("ix_migration_audit_events_tenant_job");
    }
}
