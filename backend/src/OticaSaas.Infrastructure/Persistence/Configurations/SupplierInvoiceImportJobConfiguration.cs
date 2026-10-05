using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceImportJobConfiguration : IEntityTypeConfiguration<SupplierInvoiceImportJob>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceImportJob> builder)
    {
        builder.ToTable("supplier_invoice_import_jobs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.XmlHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.IdempotencyKey)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.TemporaryStorageKey)
            .HasMaxLength(500);

        builder.Property(x => x.FinalStorageKey)
            .HasMaxLength(500);

        builder.Property(x => x.StorageStatus)
            .HasMaxLength(50);

        builder.Property(x => x.LockedBy)
            .HasMaxLength(255);

        // Relations
        builder.HasOne(x => x.SupplierInvoice)
            .WithMany()
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.SetNull);

        // Unique constraint for idempotency
        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoice_import_jobs_tenant_idempotency_key");
    }
}
