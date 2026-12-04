using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionScheduledChangeConfiguration : IEntityTypeConfiguration<SubscriptionScheduledChange>
{
    public void Configure(EntityTypeBuilder<SubscriptionScheduledChange> builder)
    {
        builder.ToTable("subscription_scheduled_changes");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.FromPlanCode).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ToPlanCode).IsRequired().HasMaxLength(30);
        builder.Property(x => x.NewBasePrice).HasPrecision(12, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30).HasDefaultValue("pending");
        builder.Property(x => x.Reason).HasMaxLength(500);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_subscription_scheduled_changes_tenant_id");
        builder.HasIndex(x => new { x.BranchSubscriptionId, x.Status }).HasDatabaseName("ix_subscription_scheduled_changes_sub_status");

        builder.HasOne(x => x.BranchSubscription)
            .WithMany(s => s.ScheduledChanges)
            .HasForeignKey(x => x.BranchSubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
