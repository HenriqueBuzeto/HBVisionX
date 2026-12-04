using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ProductBrandSupplierConfiguration : IEntityTypeConfiguration<ProductBrandSupplier>
{
    public void Configure(EntityTypeBuilder<ProductBrandSupplier> builder)
    {
        builder.ToTable("product_brand_suppliers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.IsDefault)
            .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Tenant Isolation and Multi-Supplier Uniqueness por Marca
        builder.HasIndex(x => new { x.TenantId, x.BrandId, x.SupplierId })
            .IsUnique()
            .HasDatabaseName("ux_product_brand_suppliers_tenant_brand_supplier")
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.SupplierId })
            .HasDatabaseName("ix_product_brand_suppliers_tenant_supplier_id");

        builder.HasOne(x => x.Brand)
            .WithMany(x => x.BrandSuppliers)
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
