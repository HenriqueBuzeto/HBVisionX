using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("product_variants");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Sku).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Attributes).HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.Sku })
            .IsUnique()
            .HasDatabaseName("ux_product_variants_tenant_sku");

        // Partial unique index for Ean (handled via partial index if supported, or via EF builder)
        builder.HasIndex(x => new { x.TenantId, x.Ean })
            .HasFilter("ean IS NOT NULL AND ean <> ''")
            .IsUnique()
            .HasDatabaseName("ux_product_variants_tenant_ean");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .HasDatabaseName("ix_product_variants_tenant_product_id");

        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.IsActive })
            .HasDatabaseName("ix_product_variants_tenant_product_active");

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
