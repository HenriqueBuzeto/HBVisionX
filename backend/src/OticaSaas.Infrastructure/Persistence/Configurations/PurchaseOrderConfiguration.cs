using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("purchase_orders");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Version)
            .IsConcurrencyToken();

        builder.Property(x => x.OrderType)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.Priority)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.PaymentCondition)
            .HasMaxLength(250);

        builder.Property(x => x.ExternalReference)
            .HasMaxLength(100);

        // Numeric precision configurations
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.ItemsDiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.GeneralDiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.FreightAmount).HasPrecision(18, 2);
        builder.Property(x => x.InsuranceAmount).HasPrecision(18, 2);
        builder.Property(x => x.OtherExpensesAmount).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedTaxesAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);

        builder.Property(x => x.OrderSnapshotHash)
            .HasMaxLength(64);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.PurchaseOrder)
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_purchase_orders_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_purchase_orders_tenant_branch");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.OrderNumber })
            .IsUnique()
            .HasDatabaseName("ux_purchase_orders_tenant_branch_number");
    }
}
