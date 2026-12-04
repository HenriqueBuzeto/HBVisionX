using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class PlatformCustomerGroupConfiguration : IEntityTypeConfiguration<PlatformCustomerGroup>
{
    public void Configure(EntityTypeBuilder<PlatformCustomerGroup> builder)
    {
        builder.ToTable("platform_customer_groups");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Code).HasMaxLength(50);
        builder.Property(x => x.ContactName).HasMaxLength(100);
        builder.Property(x => x.ContactEmail).HasMaxLength(100);
        builder.Property(x => x.ContactPhone).HasMaxLength(30);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20).HasDefaultValue("active");
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_platform_customer_groups_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.Code }).HasDatabaseName("ux_platform_customer_groups_code").IsUnique();
    }
}
