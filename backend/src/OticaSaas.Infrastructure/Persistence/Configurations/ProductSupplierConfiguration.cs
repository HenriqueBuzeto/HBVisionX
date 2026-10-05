using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ProductSupplierConfiguration : IEntityTypeConfiguration<ProductSupplier>
{
    public void Configure(EntityTypeBuilder<ProductSupplier> builder)
    {
        builder.ToTable("product_suppliers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SupplierProductCode).HasMaxLength(100);
        builder.Property(x => x.SupplierReference).HasMaxLength(100);
        builder.Property(x => x.LastCost).HasPrecision(12, 2);
        builder.Property(x => x.IsPreferred).HasDefaultValue(false);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Tenant Isolation and Multi-Supplier Uniqueness
        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.SupplierId })
            .IsUnique()
            .HasDatabaseName("ux_product_suppliers_tenant_product_supplier")
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.SupplierId })
            .HasDatabaseName("ix_product_suppliers_tenant_supplier_id");

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
