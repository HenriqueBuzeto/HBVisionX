using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerGroupConfiguration : IEntityTypeConfiguration<CustomerGroup>
{
    public void Configure(EntityTypeBuilder<CustomerGroup> b)
    {
        b.ToTable("customer_groups");

        b.HasKey(x => x.Id).HasName("pk_customer_groups");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.Name).HasColumnType("text").IsRequired();
        b.Property(x => x.Description).HasColumnType("text");
        b.Property(x => x.DefaultDiscountPercentage).HasPrecision(8, 4);

        b.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName("ux_customer_groups_tenant_name_not_deleted")
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.Active })
            .HasDatabaseName("ix_customer_groups_tenant_active");
    }
}
