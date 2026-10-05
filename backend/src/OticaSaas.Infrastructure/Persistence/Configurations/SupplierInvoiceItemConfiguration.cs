using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceItemConfiguration : IEntityTypeConfiguration<SupplierInvoiceItem>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceItem> builder)
    {
        builder.ToTable("supplier_invoice_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SupplierProductCode)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.Ncm)
            .IsRequired()
            .HasMaxLength(8);

        builder.Property(x => x.Cest)
            .HasMaxLength(7);

        builder.Property(x => x.Cfop)
            .IsRequired()
            .HasMaxLength(4);

        builder.Property(x => x.CommercialUnit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.CommercialQuantity)
            .HasPrecision(18, 4);

        builder.Property(x => x.CommercialUnitValue)
            .HasPrecision(18, 4);

        builder.Property(x => x.TaxableUnit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.TaxableQuantity)
            .HasPrecision(18, 4);

        builder.Property(x => x.TaxableUnitValue)
            .HasPrecision(18, 4);

        builder.Property(x => x.Gtin)
            .HasMaxLength(14);

        builder.Property(x => x.TaxableGtin)
            .HasMaxLength(14);

        builder.Property(x => x.ProductTotal)
            .HasPrecision(18, 2);

        builder.Property(x => x.Discount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Freight)
            .HasPrecision(18, 2);

        builder.Property(x => x.Insurance)
            .HasPrecision(18, 2);

        builder.Property(x => x.OtherExpenses)
            .HasPrecision(18, 2);

        builder.Property(x => x.MappingStatus)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ConversionFactorSnapshot)
            .HasPrecision(18, 4);

        builder.Property(x => x.StockUnit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.CalculatedStockQuantity)
            .HasPrecision(18, 4);

        builder.Property(x => x.MappingSourceSnapshot)
            .HasMaxLength(50);

        builder.Property(x => x.MappingConfidenceSnapshot)
            .HasPrecision(5, 2);

        // Relations
        builder.HasOne(x => x.SupplierInvoice)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ProductVariant)
            .WithMany()
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PurchaseOrderItem)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
