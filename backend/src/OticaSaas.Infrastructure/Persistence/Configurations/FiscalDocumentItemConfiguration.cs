using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalDocumentItemConfiguration : IEntityTypeConfiguration<FiscalDocumentItem>
{
    public void Configure(EntityTypeBuilder<FiscalDocumentItem> builder)
    {
        builder.ToTable("fiscal_document_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Description).IsRequired().HasMaxLength(240);
        builder.Property(x => x.Ncm).HasMaxLength(16);
        builder.Property(x => x.Cest).HasMaxLength(16);
        builder.Property(x => x.Cfop).HasMaxLength(16);
        builder.Property(x => x.Unit).IsRequired().HasMaxLength(8);

        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 4);
        builder.Property(x => x.Discount).HasPrecision(18, 4);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FiscalDocumentId })
            .HasDatabaseName("ix_fiscal_document_items_tenant_branch_document_id");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .HasDatabaseName("ix_fiscal_document_items_tenant_product_id");

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
