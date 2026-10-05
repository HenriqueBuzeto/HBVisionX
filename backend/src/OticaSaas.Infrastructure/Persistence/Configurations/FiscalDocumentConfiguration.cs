using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalDocumentConfiguration : IEntityTypeConfiguration<FiscalDocument>
{
    public void Configure(EntityTypeBuilder<FiscalDocument> builder)
    {
        builder.ToTable("fiscal_documents");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Model).IsRequired().HasMaxLength(8).HasDefaultValue("65");
        builder.Property(x => x.OperationType).IsRequired().HasMaxLength(32).HasDefaultValue("sale");
        builder.Property(x => x.Environment).IsRequired().HasMaxLength(32).HasDefaultValue("homologation");
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("draft");

        builder.Property(x => x.AccessKey).HasMaxLength(64);
        builder.Property(x => x.Protocol).HasMaxLength(64);
        builder.Property(x => x.ReceiptNumber).HasMaxLength(64);
        builder.Property(x => x.SefazStatusCode).HasMaxLength(16);
        builder.Property(x => x.SefazMessage).HasMaxLength(1024);

        // New properties mappings
        builder.Property(x => x.XmlContent).HasColumnType("text");
        builder.Property(x => x.DanfeContent).HasColumnType("bytea");
        builder.Property(x => x.ProviderName).HasMaxLength(64);
        builder.Property(x => x.LastError).HasColumnType("text");
        builder.Property(x => x.CancellationReason).HasMaxLength(256);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_fiscal_documents_tenant_id");

        // Unique index: tenant_id + branch_id + sale_id (prevent multiple documents per sale)
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.SaleId })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_documents_tenant_branch_sale")
            .HasFilter("\"sale_id\" IS NOT NULL AND \"deleted_at\" IS NULL");

        // Partial unique index: tenant_id + branch_id + idempotency_key (prevent duplicate submissions)
        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_documents_tenant_branch_idempotency")
            .HasFilter("\"idempotency_key\" IS NOT NULL AND \"deleted_at\" IS NULL");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.FiscalDocument)
            .HasForeignKey(x => x.FiscalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Events)
            .WithOne(x => x.FiscalDocument)
            .HasForeignKey(x => x.FiscalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Files)
            .WithOne(x => x.FiscalDocument)
            .HasForeignKey(x => x.FiscalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
