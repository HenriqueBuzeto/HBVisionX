using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockImportDiscrepancyConfiguration : IEntityTypeConfiguration<StockImportDiscrepancy>
{
    public void Configure(EntityTypeBuilder<StockImportDiscrepancy> builder)
    {
        builder.ToTable("stock_import_discrepancies");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ExpectedValue)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.ReceivedValue)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.HasOne(x => x.SupplierInvoice)
            .WithMany()
            .HasForeignKey(x => x.SupplierInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_stock_import_discrepancies_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_stock_import_discrepancies_tenant_branch");
    }
}
