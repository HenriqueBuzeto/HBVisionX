using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockBalanceConfiguration : IEntityTypeConfiguration<StockBalance>
{
    public void Configure(EntityTypeBuilder<StockBalance> builder)
    {
        builder.ToTable("stock_balances", t =>
        {
            t.HasCheckConstraint("ck_stock_balances_physical_qty_non_negative", "\"physical_quantity\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_reserved_qty_non_negative", "\"reserved_quantity\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_blocked_qty_non_negative", "\"blocked_quantity\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_quarantine_qty_non_negative", "\"quarantine_quantity\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_cost_status", "\"cost_status\" IN ('FINAL', 'UNAVAILABLE')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status).IsRequired().HasDefaultValue("active");

        builder.Property(x => x.PhysicalQuantity).HasPrecision(18, 2);
        builder.Property(x => x.ReservedQuantity).HasPrecision(18, 2);
        builder.Property(x => x.BlockedQuantity).HasPrecision(18, 2);
        builder.Property(x => x.QuarantineQuantity).HasPrecision(18, 2);

        builder.Property(x => x.LegacyInTransferQuantity).HasPrecision(18, 2).HasDefaultValue(0);
        builder.Property(x => x.LegacyInConditionalQuantity).HasPrecision(18, 2).HasDefaultValue(0);
        builder.Property(x => x.LegacyConsignedQuantity).HasPrecision(18, 2).HasDefaultValue(0);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.Property(x => x.AverageCost).HasPrecision(18, 4);
        builder.Property(x => x.CostStatus).HasMaxLength(30).IsRequired().HasDefaultValue("UNAVAILABLE");
        builder.Property(x => x.CostUpdatedAt);

        builder.Ignore(x => x.AvailableQuantity); // Calculated property
        builder.Ignore(x => x.InventoryValue); // Calculated property

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_stock_balances_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId, x.ProductId, x.ProductVariantId })
            .IsUnique()
            .HasFilter("product_variant_id IS NOT NULL")
            .HasDatabaseName("ux_stock_balances_with_variant");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId, x.ProductId })
            .IsUnique()
            .HasFilter("product_variant_id IS NULL")
            .HasDatabaseName("ux_stock_balances_without_variant");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .HasDatabaseName("ix_stock_balances_tenant_product");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId })
            .HasDatabaseName("ix_stock_balances_tenant_branch_warehouse");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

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
