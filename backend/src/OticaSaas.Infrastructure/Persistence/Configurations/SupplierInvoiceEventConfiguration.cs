using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceEventConfiguration : IEntityTypeConfiguration<SupplierInvoiceEvent>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceEvent> builder)
    {
        builder.ToTable("supplier_invoice_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AccessKey)
            .IsRequired()
            .HasMaxLength(44);

        builder.Property(x => x.EventType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.EventCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.EventStatusCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.EventDescription)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.Protocol)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.XmlHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        // Relations
        builder.HasOne(x => x.SupplierInvoice)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.XmlFile)
            .WithMany()
            .HasForeignKey(x => x.XmlFileId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique indexes
        builder.HasIndex(x => new { x.TenantId, x.AccessKey, x.EventType, x.EventSequence })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoice_events_tenant_key_type_seq");
    }
}
