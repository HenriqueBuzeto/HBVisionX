using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceProductMappingConfiguration : IEntityTypeConfiguration<SupplierInvoiceProductMapping>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceProductMapping> builder)
    {
        builder.ToTable("supplier_invoice_product_mappings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SupplierProductCode)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.CommercialUnit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ConversionFactor)
            .HasPrecision(18, 4);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.MappingSource)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Confidence)
            .HasPrecision(5, 2);

        // Relations
        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ProductVariant)
            .WithMany()
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique indexes
        builder.HasIndex(x => new { x.TenantId, x.SupplierId, x.SupplierProductCode, x.CommercialUnit })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoice_product_mappings");
    }
}
