using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities.Inventory;

namespace OticaSaas.Infrastructure.Persistence.Configurations.Inventory;

public class StockInventoryConfiguration : IEntityTypeConfiguration<StockInventory>
{
    public void Configure(EntityTypeBuilder<StockInventory> builder)
    {
        builder.ToTable("stock_inventories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.InventoryNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("DRAFT");
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        
        builder.Property(x => x.CancelReason).HasMaxLength(500);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_stock_inventories_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.InventoryNumber }).IsUnique().HasDatabaseName("ux_stock_inventories_number");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
