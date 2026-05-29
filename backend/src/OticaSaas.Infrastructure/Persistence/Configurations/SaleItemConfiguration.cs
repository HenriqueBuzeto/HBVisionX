using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> b)
    {
        b.ToTable("sale_items");

        b.HasKey(x => x.Id).HasName("pk_sale_items");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.Description).HasColumnType("text").IsRequired();
        b.Property(x => x.Quantity).HasPrecision(12, 3);
        b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Property(x => x.LineTotal).HasPrecision(12, 2);

        b.Property(x => x.DiscountSource).HasColumnType("text");
        b.Property(x => x.DiscountPercentage).HasPrecision(12, 4);
        b.Property(x => x.DiscountValue).HasPrecision(12, 2);

        b.HasIndex(x => x.SaleId).HasDatabaseName("ix_sale_items_sale_id");
        b.HasIndex(x => new { x.TenantId, x.BranchId }).HasDatabaseName("ix_sale_items_tenant_id_branch_id");
        b.HasIndex(x => new { x.TenantId, x.ProductId }).HasDatabaseName("ix_sale_items_tenant_id_product_id");

        b.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_sale_items_products_product_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.Sale)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.SaleId)
            .HasConstraintName("fk_sale_items_sales_sale_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sale_items_quantity_positive", "quantity > 0");
            t.HasCheckConstraint("ck_sale_items_totals_nonnegative", "unit_price >= 0 AND line_total >= 0");
            t.HasCheckConstraint("ck_sale_items_discount_nonnegative", "discount_percentage >= 0 AND discount_value >= 0");
        });
    }
}
