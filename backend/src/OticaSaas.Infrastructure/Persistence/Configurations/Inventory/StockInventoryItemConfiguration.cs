using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities.Inventory;

namespace OticaSaas.Infrastructure.Persistence.Configurations.Inventory;

public class StockInventoryItemConfiguration : IEntityTypeConfiguration<StockInventoryItem>
{
    public void Configure(EntityTypeBuilder<StockInventoryItem> builder)
    {
        builder.ToTable("stock_inventory_items");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SnapshotQuantity).HasPrecision(18, 2);
        builder.Property(x => x.FinalCountedQuantity).HasPrecision(18, 2);
        builder.Property(x => x.ExpectedAtFinalCount).HasPrecision(18, 2);
        builder.Property(x => x.DifferenceQuantity).HasPrecision(18, 2);
        
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.InventoryId).HasDatabaseName("ix_stock_inventory_items_inventory_id");
        builder.HasIndex(x => new { x.InventoryId, x.ProductId, x.ProductVariantId }).IsUnique().HasDatabaseName("ux_stock_inventory_items_product");

        builder.HasOne(x => x.Inventory)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ProductVariant)
            .WithMany()
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
