using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProductBrandConfiguration : IEntityTypeConfiguration<ProductBrand>
{
    public void Configure(EntityTypeBuilder<ProductBrand> builder)
    {
        builder.ToTable("product_brands");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Code)
            .HasMaxLength(50);

        builder.Property(x => x.NormalizedName)
            .IsRequired()
            .HasDefaultValue(string.Empty)
            .HasMaxLength(200);

        builder.Property(x => x.ManufacturerName)
            .HasMaxLength(200);

        builder.Property(x => x.Segment)
            .HasMaxLength(100);

        builder.Property(x => x.SuggestedMarkupPercent)
            .HasPrecision(8, 2);

        builder.Property(x => x.RepresentativeName)
            .HasMaxLength(150);

        builder.Property(x => x.RepresentativePhone)
            .HasMaxLength(30);

        builder.Property(x => x.RepresentativeEmail)
            .HasMaxLength(150);

        builder.Property(x => x.Notes)
            .HasMaxLength(1000);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Chave composta para Composite Tenant FK
        builder.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_product_brands_tenant_id")
            .IsUnique();

        // Índice único por NormalizedName respeitando soft delete
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName })
            .HasDatabaseName("ux_product_brands_tenant_normalized_name")
            .IsUnique()
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.DefaultSupplierId })
            .HasDatabaseName("ix_product_brands_tenant_default_supplier_id");

        builder.HasOne(x => x.DefaultSupplier)
            .WithMany()
            .HasForeignKey(x => x.DefaultSupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.BrandSuppliers)
            .WithOne(x => x.Brand)
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
