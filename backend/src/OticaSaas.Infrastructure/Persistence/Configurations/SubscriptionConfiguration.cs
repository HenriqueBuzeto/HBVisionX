using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", t =>
        {
            t.HasCheckConstraint("ck_subscriptions_status", "\"status\" IN ('trialing','active','past_due','suspended','canceled')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("trialing")
            .HasMaxLength(30);

        builder.Property(x => x.PastDueAt);
        builder.Property(x => x.SuspendedAt);
        builder.Property(x => x.ReactivatedAt);

        builder.Property(x => x.PlanCode)
            .IsRequired()
            .HasDefaultValue("default")
            .HasMaxLength(80);

        builder.Property(x => x.MonthlyAmount)
            .HasPrecision(12, 2)
            .HasDefaultValue(0m);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasDefaultValue("BRL")
            .HasMaxLength(10);

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasDefaultValue("none")
            .HasMaxLength(30);

        builder.Property(x => x.ProviderSubscriptionId)
            .HasMaxLength(120);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ux_subscriptions_tenant_id")
            .IsUnique();

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_subscriptions_tenant_status");
    }
}
