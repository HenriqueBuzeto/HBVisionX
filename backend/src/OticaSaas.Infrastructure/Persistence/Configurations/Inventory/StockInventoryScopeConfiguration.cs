using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities.Inventory;

namespace OticaSaas.Infrastructure.Persistence.Configurations.Inventory;

public class StockInventoryScopeConfiguration : IEntityTypeConfiguration<StockInventoryScope>
{
    public void Configure(EntityTypeBuilder<StockInventoryScope> builder)
    {
        builder.ToTable("stock_inventory_scopes");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.ScopeType).HasMaxLength(50).IsRequired();
        
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasOne(x => x.Inventory)
            .WithOne(x => x.Scope)
            .HasForeignKey<StockInventoryScope>(x => x.InventoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
