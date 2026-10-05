using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities.Inventory;

namespace OticaSaas.Infrastructure.Persistence.Configurations.Inventory;

public class StockInventoryCountConfiguration : IEntityTypeConfiguration<StockInventoryCount>
{
    public void Configure(EntityTypeBuilder<StockInventoryCount> builder)
    {
        builder.ToTable("stock_inventory_counts");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.CountedQuantity).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.InventoryItemId).HasDatabaseName("ix_stock_inventory_counts_item_id");

        builder.HasOne(x => x.InventoryItem)
            .WithMany(x => x.Counts)
            .HasForeignKey(x => x.InventoryItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
