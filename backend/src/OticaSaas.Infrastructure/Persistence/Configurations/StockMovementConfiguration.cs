using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements", t =>
        {
            t.HasCheckConstraint("ck_stock_movements_cost_status", "\"cost_status\" IN ('FINAL', 'UNAVAILABLE', 'PROVISIONAL')");
            t.HasCheckConstraint("ck_stock_movements_valuation_source", "\"valuation_source\" IS NULL OR \"valuation_source\" IN ('INVENTORY_WEIGHTED_AVERAGE', 'PURCHASE_RECONCILIATION', 'UNAVAILABLE')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.MovementType).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasDefaultValue("posted");
        
        builder.Property(x => x.LedgerSequence)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PhysicalDelta).HasPrecision(18, 2);
        builder.Property(x => x.ReservedDelta).HasPrecision(18, 2);
        builder.Property(x => x.BlockedDelta).HasPrecision(18, 2);
        builder.Property(x => x.QuarantineDelta).HasPrecision(18, 2);

        builder.Property(x => x.PhysicalBefore).HasPrecision(18, 2);
        builder.Property(x => x.PhysicalAfter).HasPrecision(18, 2);
        builder.Property(x => x.ReservedBefore).HasPrecision(18, 2);
        builder.Property(x => x.ReservedAfter).HasPrecision(18, 2);
        builder.Property(x => x.BlockedBefore).HasPrecision(18, 2);
        builder.Property(x => x.BlockedAfter).HasPrecision(18, 2);
        builder.Property(x => x.QuarantineBefore).HasPrecision(18, 2);
        builder.Property(x => x.QuarantineAfter).HasPrecision(18, 2);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_stock_movements_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId, x.CreatedAt })
            .HasDatabaseName("ix_stock_movements_tenant_branch_warehouse_created_at_desc");

        builder.HasIndex(x => x.LedgerSequence)
            .IsUnique()
            .HasDatabaseName("ux_stock_movements_ledger_sequence");

        builder.HasIndex(x => new { x.TenantId, x.ProductId, x.CreatedAt })
            .HasDatabaseName("ix_stock_movements_tenant_product_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId })
            .HasDatabaseName("ix_stock_movements_tenant_reference");

        builder.HasIndex(x => new { x.TenantId, x.ReferenceType, x.ReferenceId, x.MovementType, x.PostingId })
            .IsUnique()
            .HasDatabaseName("ux_stock_movements_idempotency");

        builder.Property(x => x.CostStatus)
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue("UNAVAILABLE");

        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
        builder.Property(x => x.ValueDelta).HasPrecision(18, 4);
        builder.Property(x => x.ValuationSource).HasMaxLength(50);
        builder.Property(x => x.AverageCostBefore).HasPrecision(18, 4);
        builder.Property(x => x.AverageCostAfter).HasPrecision(18, 4);

        builder.Property(x => x.PostingId).HasMaxLength(250);
        builder.Property(x => x.CorrelationId).HasMaxLength(250).IsRequired(false);
        builder.Property(x => x.ReversalOfMovementId);
        builder.Property(x => x.SourceModule).HasMaxLength(100);

        builder.HasOne(x => x.ProductVariant)
            .WithMany()
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
