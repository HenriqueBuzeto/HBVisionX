using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerBlockConfiguration : IEntityTypeConfiguration<CustomerBlock>
{
    public void Configure(EntityTypeBuilder<CustomerBlock> b)
    {
        b.ToTable("customer_blocks", t =>
        {
            t.HasCheckConstraint(
                "ck_customer_blocks_severity_valid",
                "severity IN ('warning','block_sale','block_credit','block_all')");
        });

        b.HasKey(x => x.Id).HasName("pk_customer_blocks");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.BlockType).HasColumnType("text").IsRequired();
        b.Property(x => x.Reason).HasColumnType("text");
        b.Property(x => x.Severity).HasColumnType("text").IsRequired();

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => x.TenantId).HasDatabaseName("ix_customer_blocks_tenant_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.Active })
            .HasDatabaseName("ix_customer_blocks_tenant_customer_active_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_customer_blocks_tenant_customer_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_customer_blocks_customers_customer_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
