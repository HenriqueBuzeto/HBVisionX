using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class PlatformCouponConfiguration : IEntityTypeConfiguration<PlatformCoupon>
{
    public void Configure(EntityTypeBuilder<PlatformCoupon> builder)
    {
        builder.ToTable("platform_coupons");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Description)
            .HasMaxLength(250)
            .HasDefaultValue(string.Empty);

        builder.Property(x => x.DiscountType)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("percentage");

        builder.Property(x => x.DiscountValue)
            .HasPrecision(12, 2)
            .HasDefaultValue(0.00m);

        builder.Property(x => x.TargetPlanCode)
            .HasMaxLength(50);

        builder.Property(x => x.MinimumAmount)
            .HasPrecision(12, 2);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("ux_platform_coupons_code");

        builder.HasIndex(x => x.TargetLegalEntityId)
            .HasDatabaseName("ix_platform_coupons_target_legal_entity");

        builder.HasIndex(x => x.TargetTenantId)
            .HasDatabaseName("ix_platform_coupons_target_tenant");

        builder.HasOne(x => x.TargetLegalEntity)
            .WithMany()
            .HasForeignKey(x => x.TargetLegalEntityId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.TargetTenant)
            .WithMany()
            .HasForeignKey(x => x.TargetTenantId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
