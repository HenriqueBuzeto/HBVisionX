using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities.Inventory;

namespace OticaSaas.Infrastructure.Persistence.Configurations.Inventory;

public class StockInventoryStatusHistoryConfiguration : IEntityTypeConfiguration<StockInventoryStatusHistory>
{
    public void Configure(EntityTypeBuilder<StockInventoryStatusHistory> builder)
    {
        builder.ToTable("stock_inventory_status_histories");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.FromStatus).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ToStatus).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.InventoryId).HasDatabaseName("ix_stock_inventory_status_histories_inventory_id");

        builder.HasOne(x => x.Inventory)
            .WithMany(x => x.StatusHistories)
            .HasForeignKey(x => x.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
