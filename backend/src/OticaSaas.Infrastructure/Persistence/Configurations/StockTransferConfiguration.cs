using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("stock_transfers");

        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.TransferNumber).HasMaxLength(50).IsRequired();
        
        builder.Property(t => t.OriginBranchId).IsRequired();
        builder.Property(t => t.OriginWarehouseId).IsRequired();
        builder.Property(t => t.DestinationBranchId).IsRequired();
        builder.Property(t => t.DestinationWarehouseId).IsRequired();
        
        builder.Property(t => t.LegalClassification).HasMaxLength(60).IsRequired().HasDefaultValue("UNCLASSIFIED_BLOCKED");
        builder.Property(t => t.Status).HasMaxLength(50).IsRequired().HasDefaultValue("DRAFT");
        builder.Property(t => t.FiscalStatus).HasMaxLength(50).IsRequired().HasDefaultValue("NOT_REQUIRED");
        
        builder.Property(t => t.FiscalDocumentKey).HasMaxLength(60);
        builder.Property(t => t.FiscalOperationNature).HasMaxLength(255);
        builder.Property(t => t.FiscalNotes).HasMaxLength(1000);
        builder.Property(t => t.Reason).HasMaxLength(255);
        builder.Property(t => t.Notes).HasMaxLength(1000);
        
        builder.Property(t => t.Version).IsConcurrencyToken();
        
        builder.HasOne(t => t.OriginBranch)
               .WithMany()
               .HasForeignKey(t => t.OriginBranchId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.OriginWarehouse)
               .WithMany()
               .HasForeignKey(t => t.OriginWarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.DestinationBranch)
               .WithMany()
               .HasForeignKey(t => t.DestinationBranchId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.DestinationWarehouse)
               .WithMany()
               .HasForeignKey(t => t.DestinationWarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.FiscalDocument)
               .WithMany()
               .HasForeignKey(t => t.FiscalDocumentId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(t => t.Items)
               .WithOne(i => i.StockTransfer)
               .HasForeignKey(i => i.StockTransferId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(t => t.Discrepancies)
               .WithOne(d => d.StockTransfer)
               .HasForeignKey(d => d.StockTransferId)
               .OnDelete(DeleteBehavior.Cascade);
               
        builder.HasIndex(t => new { t.TenantId, t.TransferNumber }).IsUnique();
        builder.HasIndex(t => new { t.TenantId, t.Status });
        builder.HasIndex(t => new { t.TenantId, t.LegalClassification });
        builder.HasIndex(t => new { t.TenantId, t.FiscalStatus });
        builder.HasIndex(t => new { t.TenantId, t.OriginBranchId });
        builder.HasIndex(t => new { t.TenantId, t.DestinationBranchId });
    }
}

public class StockTransferItemConfiguration : IEntityTypeConfiguration<StockTransferItem>
{
    public void Configure(EntityTypeBuilder<StockTransferItem> builder)
    {
        builder.ToTable("stock_transfer_items");

        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.ProductId).IsRequired();
        
        builder.Property(t => t.RequestedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.ApprovedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.DispatchedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.ReceivedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.DamagedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);
        builder.Property(t => t.RejectedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.UnitCost).HasPrecision(18, 4);

        builder.HasOne(t => t.Product)
               .WithMany()
               .HasForeignKey(t => t.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ProductVariant)
               .WithMany()
               .HasForeignKey(t => t.ProductVariantId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(t => t.Discrepancies)
               .WithOne(d => d.StockTransferItem)
               .HasForeignKey(d => d.StockTransferItemId)
               .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasIndex(t => t.StockTransferId);
    }
}

public class StockTransferDiscrepancyConfiguration : IEntityTypeConfiguration<StockTransferDiscrepancy>
{
    public void Configure(EntityTypeBuilder<StockTransferDiscrepancy> builder)
    {
        builder.ToTable("stock_transfer_discrepancies");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.DiscrepancyType).HasMaxLength(30).IsRequired();
        builder.Property(d => d.Status).HasMaxLength(30).IsRequired().HasDefaultValue("PENDING");
        builder.Property(d => d.Reason).HasMaxLength(255).IsRequired();
        builder.Property(d => d.Notes).HasMaxLength(1000);
        builder.Property(d => d.ResolutionNotes).HasMaxLength(1000);

        builder.Property(d => d.ExpectedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(d => d.ReceivedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(d => d.DiscrepancyQuantity).HasPrecision(18, 4).IsRequired();

        builder.HasOne(d => d.Product)
               .WithMany()
               .HasForeignKey(d => d.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.TenantId, d.StockTransferId });
        builder.HasIndex(d => new { d.TenantId, d.Status });
    }
}
