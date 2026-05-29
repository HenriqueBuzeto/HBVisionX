using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.OccurredAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.Metadata)
            .HasColumnType("jsonb");

        builder.Property(x => x.Before)
            .HasColumnType("jsonb");

        builder.Property(x => x.After)
            .HasColumnType("jsonb");

        builder.Property(x => x.IpAddress)
            .HasMaxLength(45); // IPv6

        builder.Property(x => x.Source)
            .HasMaxLength(100);

        builder.HasIndex(x => new { x.TenantId, x.OccurredAt })
            .HasDatabaseName("ix_audit_events_tenant_occurred_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId })
            .HasDatabaseName("ix_audit_events_tenant_entity");

        builder.HasIndex(x => new { x.TenantId, x.ActorUserId, x.OccurredAt })
            .HasDatabaseName("ix_audit_events_tenant_actor_occurred_at");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.OccurredAt })
            .HasDatabaseName("ix_audit_events_tenant_branch_occurred_at");
    }
}
