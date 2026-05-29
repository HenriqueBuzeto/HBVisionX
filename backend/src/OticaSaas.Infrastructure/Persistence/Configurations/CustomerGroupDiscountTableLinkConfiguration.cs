using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerGroupDiscountTableLinkConfiguration : IEntityTypeConfiguration<CustomerGroupDiscountTableLink>
{
    public void Configure(EntityTypeBuilder<CustomerGroupDiscountTableLink> b)
    {
        b.ToTable("customer_group_discount_table_links");

        b.HasKey(x => x.Id).HasName("pk_customer_group_discount_table_links");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.TenantId, x.CustomerGroupId })
            .HasDatabaseName("ix_customer_group_discount_table_links_tenant_customer_group_id");

        b.HasIndex(x => new { x.TenantId, x.DiscountTableId })
            .HasDatabaseName("ix_customer_group_discount_table_links_tenant_discount_table_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerGroupId, x.DiscountTableId })
            .IsUnique()
            .HasDatabaseName("ux_customer_group_discount_table_links_tenant_group_discount_table_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.CustomerGroup)
            .WithMany()
            .HasForeignKey(x => x.CustomerGroupId)
            .HasConstraintName("fk_customer_group_discount_table_links_customer_groups_customer_group_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.DiscountTable)
            .WithMany()
            .HasForeignKey(x => x.DiscountTableId)
            .HasConstraintName("fk_customer_group_discount_table_links_discount_tables_discount_table_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
