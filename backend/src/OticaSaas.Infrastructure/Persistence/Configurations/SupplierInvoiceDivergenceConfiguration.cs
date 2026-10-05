using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceDivergenceConfiguration : IEntityTypeConfiguration<SupplierInvoiceDivergence>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceDivergence> builder)
    {
        builder.ToTable("supplier_invoice_divergences");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.DivergenceType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Severity)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ExpectedValue)
            .HasMaxLength(250);

        builder.Property(x => x.ActualValue)
            .HasMaxLength(250);

        builder.Property(x => x.DifferenceValue)
            .HasPrecision(18, 4);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ResolutionType)
            .HasMaxLength(50);

        // Relations
        builder.HasOne(x => x.SupplierInvoice)
            .WithMany(x => x.Divergences)
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SupplierInvoiceItem)
            .WithMany()
            .HasForeignKey(x => x.SupplierInvoiceItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PurchaseOrder)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PurchaseOrderItem)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
