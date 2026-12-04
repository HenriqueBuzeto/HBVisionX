using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class BranchSubscriptionConfiguration : IEntityTypeConfiguration<BranchSubscription>
{
    public void Configure(EntityTypeBuilder<BranchSubscription> builder)
    {
        builder.ToTable("branch_subscriptions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.PlanCode).IsRequired().HasMaxLength(30).HasDefaultValue("BASIC");
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30).HasDefaultValue("active");

        builder.Property(x => x.BaseMonthlyPrice).HasPrecision(12, 2);
        builder.Property(x => x.DiscountPercentage).HasPrecision(5, 2).HasDefaultValue(0.00m);
        builder.Property(x => x.FinalMonthlyPrice).HasPrecision(12, 2);
        builder.Property(x => x.NetworkStorePosition).HasDefaultValue(1);

        builder.Property(x => x.CommercialDiscountType).HasMaxLength(30).HasDefaultValue("standard");
        builder.Property(x => x.CommercialDiscountExpiresAt);
        builder.Property(x => x.CommercialDiscountRemainingCycles);
        builder.Property(x => x.CommercialDiscountApprovedBy);
        builder.Property(x => x.CommercialDiscountReason).HasMaxLength(500);
        builder.Property(x => x.AppliedCouponCode).HasMaxLength(50);

        // OCC Concurrency Token
        builder.Property(x => x.ConcurrencyToken).IsConcurrencyToken().HasDefaultValue(1);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_branch_subscriptions_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.BranchId }).HasDatabaseName("ux_branch_subscriptions_tenant_branch").IsUnique();

        builder.HasOne(x => x.Branch)
            .WithMany(b => b.Subscriptions)
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.LegalEntity)
            .WithMany(le => le.Subscriptions)
            .HasForeignKey(x => x.LegalEntityId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Contract)
            .WithMany(c => c.Subscriptions)
            .HasForeignKey(x => x.ContractId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
