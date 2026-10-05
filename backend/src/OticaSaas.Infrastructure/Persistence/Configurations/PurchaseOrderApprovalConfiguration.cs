using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PurchaseOrderApprovalConfiguration : IEntityTypeConfiguration<PurchaseOrderApproval>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderApproval> builder)
    {
        builder.ToTable("purchase_order_approvals");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Decision)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.ApprovalLimit).HasPrecision(18, 2);

        builder.Property(x => x.OrderSnapshotHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasOne(x => x.PurchaseOrder)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_purchase_order_approvals_tenant_id");

        // Partial unique index for active decisions
        builder.HasIndex(x => new { x.TenantId, x.PurchaseOrderId, x.ApprovalLevel, x.Sequence })
            .IsUnique()
            .HasFilter("invalidated_at IS NULL")
            .HasDatabaseName("ux_purchase_order_approvals_active");
    }
}
