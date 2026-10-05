using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("stock_reservations");

        builder.HasKey(r => r.Id);
        
        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.BranchId).IsRequired();
        builder.Property(r => r.WarehouseId).IsRequired();
        builder.Property(r => r.ProductId).IsRequired();
        builder.Property(r => r.ProductVariantId);

        builder.Property(r => r.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(r => r.ConsumedQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(r => r.ReleasedQuantity).HasPrecision(18, 4).IsRequired();

        builder.Property(r => r.Status).HasMaxLength(50).IsRequired();

        builder.Property(r => r.ReferenceType).HasMaxLength(100).IsRequired();
        builder.Property(r => r.ReferenceId).IsRequired();

        builder.Property(r => r.CustomerId);
        builder.Property(r => r.ExpiresAt);

        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.CreatedAt).IsRequired();

        builder.Property(r => r.ReleasedBy);
        builder.Property(r => r.ReleasedAt);

        builder.Property(r => r.CorrelationId).HasMaxLength(100);

        builder.Property(r => r.Version).IsConcurrencyToken();

        // Indices
        builder.HasIndex(r => r.TenantId);
        builder.HasIndex(r => new { r.TenantId, r.BranchId });
        builder.HasIndex(r => new { r.TenantId, r.ProductId });
        builder.HasIndex(r => new { r.TenantId, r.ReferenceId });
        builder.HasIndex(r => new { r.TenantId, r.Status });
    }
}
