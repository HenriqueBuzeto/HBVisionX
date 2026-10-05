using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceItemTaxConfiguration : IEntityTypeConfiguration<SupplierInvoiceItemTax>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceItemTax> builder)
    {
        builder.ToTable("supplier_invoice_item_taxes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TaxType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Cst)
            .HasMaxLength(10);

        builder.Property(x => x.Csosn)
            .HasMaxLength(10);

        builder.Property(x => x.BaseAmount)
            .HasPrecision(18, 4);

        builder.Property(x => x.Rate)
            .HasPrecision(5, 2);

        builder.Property(x => x.TaxAmount)
            .HasPrecision(18, 4);

        builder.Property(x => x.StBaseAmount)
            .HasPrecision(18, 4);

        builder.Property(x => x.StRate)
            .HasPrecision(5, 2);

        builder.Property(x => x.StAmount)
            .HasPrecision(18, 4);

        // Relations
        builder.HasOne(x => x.SupplierInvoiceItem)
            .WithMany(x => x.Taxes)
            .HasForeignKey(x => x.SupplierInvoiceItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
