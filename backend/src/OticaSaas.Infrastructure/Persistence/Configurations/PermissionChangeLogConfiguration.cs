using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PermissionChangeLogConfiguration : IEntityTypeConfiguration<PermissionChangeLog>
{
    public void Configure(EntityTypeBuilder<PermissionChangeLog> builder)
    {
        builder.ToTable("permission_change_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Action).IsRequired();

        builder.Property(x => x.Before)
            .HasColumnType("jsonb");

        builder.Property(x => x.After)
            .HasColumnType("jsonb");

        builder.Property(x => x.OccurredAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.OccurredAt })
            .HasDatabaseName("ix_permission_change_logs_tenant_occurred_at");
    }
}
