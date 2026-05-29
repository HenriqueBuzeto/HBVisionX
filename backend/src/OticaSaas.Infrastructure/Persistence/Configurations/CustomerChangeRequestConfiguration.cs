using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CustomerChangeRequestConfiguration : IEntityTypeConfiguration<CustomerChangeRequest>
{
    public void Configure(EntityTypeBuilder<CustomerChangeRequest> builder)
    {
        builder.ToTable("customer_change_requests");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.RequestedChanges)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.RequestedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_customer_change_requests_tenant_customer");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_customer_change_requests_tenant_status");
    }
}
