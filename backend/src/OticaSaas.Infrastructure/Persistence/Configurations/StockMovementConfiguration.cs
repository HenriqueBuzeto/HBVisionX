using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MovementType).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasDefaultValue("posted");

        builder.Property(x => x.QuantityDelta).HasPrecision(18, 2);
        builder.Property(x => x.QuantityBefore).HasPrecision(18, 2);
        builder.Property(x => x.QuantityAfter).HasPrecision(18, 2);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_stock_movements_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt })
            .HasDatabaseName("ix_stock_movements_tenant_branch_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.CreatedAt })
            .HasDatabaseName("ix_stock_movements_tenant_product_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId })
            .HasDatabaseName("ix_stock_movements_tenant_reference");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
