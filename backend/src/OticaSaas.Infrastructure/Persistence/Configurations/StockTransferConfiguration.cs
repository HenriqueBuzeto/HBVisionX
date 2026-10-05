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
        
        builder.Property(t => t.Status).HasMaxLength(50).IsRequired();
        
        builder.Property(t => t.Reason).HasMaxLength(255);
        
        builder.Property(t => t.Version).IsConcurrencyToken();
        
        builder.HasMany(t => t.Items)
               .WithOne(i => i.StockTransfer)
               .HasForeignKey(i => i.StockTransferId)
               .OnDelete(DeleteBehavior.Cascade);
               
        builder.HasIndex(t => new { t.TenantId, t.TransferNumber }).IsUnique();
        builder.HasIndex(t => new { t.TenantId, t.Status });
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
        builder.Property(t => t.RejectedQuantity).HasPrecision(18, 4).IsRequired();
        
        builder.HasIndex(t => t.StockTransferId);
    }
}
