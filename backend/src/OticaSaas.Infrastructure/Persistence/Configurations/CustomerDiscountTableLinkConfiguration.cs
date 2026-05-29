using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerDiscountTableLinkConfiguration : IEntityTypeConfiguration<CustomerDiscountTableLink>
{
    public void Configure(EntityTypeBuilder<CustomerDiscountTableLink> b)
    {
        b.ToTable("customer_discount_table_links");

        b.HasKey(x => x.Id).HasName("pk_customer_discount_table_links");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_customer_discount_table_links_tenant_customer_id");

        b.HasIndex(x => new { x.TenantId, x.DiscountTableId })
            .HasDatabaseName("ix_customer_discount_table_links_tenant_discount_table_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.DiscountTableId })
            .IsUnique()
            .HasDatabaseName("ux_customer_discount_table_links_tenant_customer_discount_table_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_customer_discount_table_links_customers_customer_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.DiscountTable)
            .WithMany()
            .HasForeignKey(x => x.DiscountTableId)
            .HasConstraintName("fk_customer_discount_table_links_discount_tables_discount_table_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
