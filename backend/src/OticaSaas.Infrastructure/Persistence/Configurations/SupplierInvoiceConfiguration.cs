using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierInvoiceConfiguration : IEntityTypeConfiguration<SupplierInvoice>
{
    public void Configure(EntityTypeBuilder<SupplierInvoice> builder)
    {
        builder.ToTable("supplier_invoices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.InvoiceNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.AccessKey)
            .IsRequired()
            .HasMaxLength(44);

        builder.Property(x => x.Series)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.Model)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.IssuerCnpj)
            .IsRequired()
            .HasMaxLength(14);

        builder.Property(x => x.IssuerName)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.RecipientCnpj)
            .IsRequired()
            .HasMaxLength(14);

        builder.Property(x => x.RecipientName)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.OperationNature)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.Purpose)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.SchemaValidationStatus)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.SignatureStatus)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.AuthorizationStatus)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.AuthorizationCode)
            .HasMaxLength(100);

        builder.Property(x => x.AuthorizationProtocol)
            .HasMaxLength(100);

        builder.Property(x => x.TotalProducts)
            .HasPrecision(18, 2);

        builder.Property(x => x.FreightAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.InsuranceAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.OtherExpensesAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.TotalTaxes)
            .HasPrecision(18, 2);

        builder.Property(x => x.InvoiceTotal)
            .HasPrecision(18, 2);

        builder.Property(x => x.XmlHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.XmlContent)
            .IsRequired(false);

        // Relations
        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SupplierCandidate)
            .WithMany()
            .HasForeignKey(x => x.SupplierCandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PurchaseOrder)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.OriginalXmlFile)
            .WithMany()
            .HasForeignKey(x => x.OriginalXmlFileId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique indexes
        builder.HasIndex(x => new { x.TenantId, x.AccessKey })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoices_tenant_access_key");

        builder.HasIndex(x => new { x.TenantId, x.XmlHash })
            .IsUnique()
            .HasDatabaseName("ux_supplier_invoices_tenant_xml_hash");

        // Constraints
        builder.ToTable(t => t.HasCheckConstraint("CK_SupplierInvoice_AccessKey_Length", "length(access_key) = 44"));
        builder.ToTable(t => t.HasCheckConstraint("CK_SupplierInvoice_SupplierOrCandidate", "supplier_id IS NOT NULL OR supplier_candidate_id IS NOT NULL"));
    }
}
