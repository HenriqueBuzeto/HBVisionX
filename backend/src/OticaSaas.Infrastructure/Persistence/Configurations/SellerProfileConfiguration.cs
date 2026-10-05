using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SellerProfileConfiguration : IEntityTypeConfiguration<SellerProfile>
{
    public void Configure(EntityTypeBuilder<SellerProfile> builder)
    {
        builder.ToTable("seller_profiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.CommissionPercent)
            .HasColumnType("numeric(8,4)")
            .HasDefaultValue(0m);

        builder.Property(x => x.MonthlyGoalAmount)
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m);

        builder.Ignore(x => x.Avatar);
        builder.Ignore(x => x.Role);
        builder.Ignore(x => x.SupervisorId);
        builder.Ignore(x => x.Supervisor);
        builder.Ignore(x => x.Status);
        builder.Ignore(x => x.Color);
        builder.Ignore(x => x.Ranking);
        builder.Ignore(x => x.KpiMonthlySales);
        builder.Ignore(x => x.KpiMonthlyCommission);
        builder.Ignore(x => x.KpiMonthlyDeals);
        builder.Ignore(x => x.KpiGoalAchievedPercent);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_seller_profiles_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.UserId })
            .IsUnique()
            .HasDatabaseName("ux_seller_profiles_tenant_user_id");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId);
    }
}
