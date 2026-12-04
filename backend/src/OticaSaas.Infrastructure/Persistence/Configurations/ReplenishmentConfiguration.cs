using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ReplenishmentPolicyConfiguration : IEntityTypeConfiguration<ReplenishmentPolicy>
{
    public void Configure(EntityTypeBuilder<ReplenishmentPolicy> builder)
    {
        builder.ToTable("replenishment_policies");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Method)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue("MIN_MAX");

        builder.Property(x => x.MinimumStock)
            .HasPrecision(14, 4)
            .HasDefaultValue(0);

        builder.Property(x => x.MaximumStock)
            .HasPrecision(14, 4)
            .HasDefaultValue(0);

        builder.Property(x => x.SafetyStock)
            .HasPrecision(14, 4)
            .HasDefaultValue(0);

        builder.Property(x => x.ReorderPoint)
            .HasPrecision(14, 4)
            .HasDefaultValue(0);

        builder.Property(x => x.MinLotSize)
            .HasPrecision(14, 4)
            .HasDefaultValue(1);

        builder.Property(x => x.MultipleLotSize)
            .HasPrecision(14, 4)
            .HasDefaultValue(1);

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.ProductId, x.ProductVariantId })
            .IsUnique()
            .HasDatabaseName("ix_replenishment_policies_scope_unique");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.PreferredSupplier)
            .WithMany()
            .HasForeignKey(x => x.PreferredSupplierId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class ReplenishmentDecisionConfiguration : IEntityTypeConfiguration<ReplenishmentDecision>
{
    public void Configure(EntityTypeBuilder<ReplenishmentDecision> builder)
    {
        builder.ToTable("replenishment_decisions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SuggestionType)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue("PENDING");

        builder.Property(x => x.SuggestedQuantity)
            .HasPrecision(14, 4);

        builder.Property(x => x.ApprovedQuantity)
            .HasPrecision(14, 4);

        builder.Property(x => x.Reason)
            .HasMaxLength(500);

        builder.Property(x => x.RejectionReason)
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_replenishment_decisions_tenant_branch_status");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Policy)
            .WithMany()
            .HasForeignKey(x => x.PolicyId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
