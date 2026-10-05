using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ToTable("product_barcodes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Barcode)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(32)
            .HasDefaultValue("ean");

        builder.Property(x => x.IsPrimary)
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Invariante 1: Código de barras único por Tenant (não pode repetir para outros produtos)
        builder.HasIndex(x => new { x.TenantId, x.Barcode })
            .IsUnique()
            .HasDatabaseName("ux_product_barcodes_tenant_barcode")
            .HasFilter("\"deleted_at\" IS NULL");

        // Invariante 2: No máximo UM código de barras principal ativo por Produto
        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .IsUnique()
            .HasDatabaseName("ux_product_barcodes_tenant_product_primary")
            .HasFilter("\"is_primary\" = true AND \"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .HasDatabaseName("ix_product_barcodes_tenant_product_id");

        builder.HasOne(x => x.Product)
            .WithMany(x => x.Barcodes)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
