using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerGroupMemberLinkConfiguration : IEntityTypeConfiguration<CustomerGroupMemberLink>
{
    public void Configure(EntityTypeBuilder<CustomerGroupMemberLink> b)
    {
        b.ToTable("customer_group_members");

        b.HasKey(x => x.Id).HasName("pk_customer_group_member_links");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_customer_group_member_links_tenant_customer_id");

        b.Property(x => x.GroupId)
            .HasColumnName("group_id");

        b.HasIndex(x => new { x.TenantId, x.GroupId })
            .HasDatabaseName("ix_customer_group_member_links_tenant_group_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.GroupId })
            .IsUnique()
            .HasDatabaseName("ux_customer_group_members_tenant_customer_group_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_customer_group_member_links_customers_customer_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.CustomerGroup)
            .WithMany()
            .HasForeignKey(x => x.GroupId)
            .HasConstraintName("fk_customer_group_members_customer_groups_group_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
