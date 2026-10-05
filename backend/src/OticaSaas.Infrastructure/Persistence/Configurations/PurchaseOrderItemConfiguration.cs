using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("purchase_order_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.SupplierProductCode)
            .HasMaxLength(50);

        builder.Property(x => x.UnitOfMeasure)
            .IsRequired()
            .HasMaxLength(10);

        // Precision configurations
        builder.Property(x => x.QuantityOrdered).HasPrecision(18, 4);
        builder.Property(x => x.QuantityReceived).HasPrecision(18, 4);
        builder.Property(x => x.QuantityCanceled).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 6);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.AdditionalAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalCost).HasPrecision(18, 2);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_purchase_order_items_tenant_id");
    }
}
