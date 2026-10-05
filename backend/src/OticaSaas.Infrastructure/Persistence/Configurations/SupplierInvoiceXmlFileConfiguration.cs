using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceXmlFileConfiguration : IEntityTypeConfiguration<SupplierInvoiceXmlFile>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceXmlFile> builder)
    {
        builder.ToTable("supplier_invoice_xml_files");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.StorageProvider)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.StorageKey)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Hash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.RetentionStatus)
            .IsRequired()
            .HasMaxLength(50);

        // Relations
        builder.HasOne(x => x.SupplierInvoice)
            .WithMany()
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ImportJob)
            .WithMany()
            .HasForeignKey(x => x.ImportJobId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique constraints
        builder.HasIndex(x => new { x.TenantId, x.Hash, x.IsOriginal })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoice_xml_files_tenant_hash_original");

        builder.HasIndex(x => new { x.TenantId, x.StorageKey })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoice_xml_files_tenant_storage_key");
    }
}
