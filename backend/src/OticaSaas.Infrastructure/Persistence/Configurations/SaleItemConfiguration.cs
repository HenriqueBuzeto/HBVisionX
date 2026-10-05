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

        b.HasIndex(x => x.ProductVariantId).HasDatabaseName("ix_sale_items_product_variant_id");

        b.HasOne(x => x.ProductVariant)
            .WithMany()
            .HasForeignKey(x => x.ProductVariantId)
            .HasConstraintName("fk_sale_items_product_variants_product_variant_id")
            .OnDelete(DeleteBehavior.SetNull);

        // Chave composta para Composite Tenant FK
        b.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_sale_items_tenant_id")
            .IsUnique();

        // Historical Economic Snapshots
        b.Property(x => x.UnitCostSnapshot).HasPrecision(18, 4);
        b.Property(x => x.TotalCostSnapshot).HasPrecision(18, 4);
        b.Property(x => x.CostSource).HasMaxLength(50).IsRequired().HasDefaultValue("UNAVAILABLE");
        b.Property(x => x.CostStatus).HasMaxLength(30).IsRequired().HasDefaultValue("UNAVAILABLE");
        b.Property(x => x.CostCapturedAt);

        // Historical Snapshots Tipados Imutáveis
        b.Property(x => x.BrandNameSnapshot).HasColumnType("text");
        b.Property(x => x.ModelCodeSnapshot).HasColumnType("text");
        b.Property(x => x.TaxonomyPathSnapshot).HasColumnType("text");
        b.Property(x => x.ColorNameSnapshot).HasColumnType("text");
        b.Property(x => x.ShapeNameSnapshot).HasColumnType("text");
        b.Property(x => x.GenderNameSnapshot).HasColumnType("text");
        b.Property(x => x.CollectionNameSnapshot).HasColumnType("text");

        b.HasIndex(x => new { x.TenantId, x.BrandIdSnapshot }).HasDatabaseName("ix_sale_items_tenant_brand_snapshot");
        b.HasIndex(x => new { x.TenantId, x.ModelIdSnapshot }).HasDatabaseName("ix_sale_items_tenant_model_snapshot");
        b.HasIndex(x => new { x.TenantId, x.TaxonomyNodeIdSnapshot }).HasDatabaseName("ix_sale_items_tenant_taxonomy_snapshot");

        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sale_items_quantity_positive", "quantity > 0");
            t.HasCheckConstraint("ck_sale_items_totals_nonnegative", "unit_price >= 0 AND line_total >= 0");
            t.HasCheckConstraint("ck_sale_items_discount_nonnegative", "discount_percentage >= 0 AND discount_value >= 0");
            t.HasCheckConstraint("ck_sale_items_cost_status", "\"cost_status\" IN ('FINAL', 'UNAVAILABLE')");
            t.HasCheckConstraint("ck_sale_items_cost_source", "\"cost_source\" IN ('INVENTORY_WEIGHTED_AVERAGE', 'UNAVAILABLE')");
        });
    }
}
