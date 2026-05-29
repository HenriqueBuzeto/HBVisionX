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

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_fiscal_documents_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_fiscal_documents_tenant_branch_status");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Model, x.Series, x.Number })
            .HasDatabaseName("ix_fiscal_documents_tenant_branch_model_series_number");

        builder.HasIndex(x => new { x.TenantId, x.AccessKey })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_documents_tenant_access_key")
            .HasFilter("\"access_key\" IS NOT NULL AND \"deleted_at\" IS NULL");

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
