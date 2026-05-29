using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class DiscountTableRuleConfiguration : IEntityTypeConfiguration<DiscountTableRule>
{
    public void Configure(EntityTypeBuilder<DiscountTableRule> b)
    {
        b.ToTable("discount_table_rules");

        b.HasKey(x => x.Id).HasName("pk_discount_table_rules");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.Property(x => x.DiscountType).HasColumnType("text").IsRequired();
        b.Property(x => x.DiscountValue).HasPrecision(12, 4);

        b.Property(x => x.ValidFrom).HasColumnType("date");
        b.Property(x => x.ValidUntil).HasColumnType("date");

        b.HasIndex(x => x.DiscountTableId)
            .HasDatabaseName("ix_discount_table_rules_discount_table_id");

        b.HasIndex(x => new { x.TenantId, x.Active })
            .HasDatabaseName("ix_discount_table_rules_tenant_active");

        b.HasOne(x => x.ProductCategory)
            .WithMany()
            .HasForeignKey(x => x.ProductCategoryId)
            .HasConstraintName("fk_discount_table_rules_product_categories_product_category_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.ProductBrand)
            .WithMany()
            .HasForeignKey(x => x.ProductBrandId)
            .HasConstraintName("fk_discount_table_rules_product_brands_product_brand_id")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_discount_table_rules_products_product_id")
            .OnDelete(DeleteBehavior.SetNull);
    }
}
