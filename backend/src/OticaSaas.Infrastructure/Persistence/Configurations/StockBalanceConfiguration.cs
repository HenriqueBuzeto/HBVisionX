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
            t.HasCheckConstraint("ck_stock_balances_physical_qty_non_negative", "\"physical_qty\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_reserved_qty_non_negative", "\"reserved_qty\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_in_transfer_qty_non_negative", "\"in_transfer_qty\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_in_conditional_qty_non_negative", "\"in_conditional_qty\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_blocked_qty_non_negative", "\"blocked_qty\" >= 0");
            t.HasCheckConstraint("ck_stock_balances_consigned_qty_non_negative", "\"consigned_qty\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status).IsRequired().HasDefaultValue("active");

        builder.Property(x => x.PhysicalQty).HasPrecision(18, 2);
        builder.Property(x => x.ReservedQty).HasPrecision(18, 2);
        builder.Property(x => x.InTransferQty).HasPrecision(18, 2);
        builder.Property(x => x.InConditionalQty).HasPrecision(18, 2);
        builder.Property(x => x.BlockedQty).HasPrecision(18, 2);
        builder.Property(x => x.ConsignedQty).HasPrecision(18, 2);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_stock_balances_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.ProductId })
            .IsUnique()
            .HasDatabaseName("ux_stock_balances_tenant_branch_product");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .HasDatabaseName("ix_stock_balances_tenant_product");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_stock_balances_tenant_branch");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
