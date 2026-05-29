using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmCustomerScoresConfiguration : IEntityTypeConfiguration<CrmCustomerScores>
{
    public void Configure(EntityTypeBuilder<CrmCustomerScores> builder)
    {
        builder.ToTable("crm_customer_scores");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.CustomerId).IsRequired();

        // RFM Scores (0-100)
        builder.Property(x => x.RecencyScore).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.FrequencyScore).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.MonetaryScore).IsRequired().HasPrecision(5, 2);

        // Engagement
        builder.Property(x => x.EngagementScore).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.MessagesSent).IsRequired();
        builder.Property(x => x.MessagesResponded).IsRequired();

        // Risk
        builder.Property(x => x.RiskScore).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.RiskReason).HasMaxLength(100);
        builder.Property(x => x.DaysSinceLastContact).IsRequired();

        // Repurchase
        builder.Property(x => x.RepurchaseScore).IsRequired().HasPrecision(5, 2);
        builder.Property(x => x.LifetimeValue).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.AverageTicket).IsRequired().HasPrecision(18, 2);
        builder.Property(x => x.PurchaseCount).IsRequired();
        builder.Property(x => x.TotalSpent).IsRequired().HasPrecision(18, 2);

        // Metadata
        builder.Property(x => x.LastCalculatedAt).IsRequired().HasDefaultValueSql("now()");
        builder.Property(x => x.LastPurchaseAt);
        builder.Property(x => x.LastContactAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique().HasDatabaseName("ix_crm_customer_scores_tenant_customer");
        builder.HasIndex(x => new { x.TenantId, x.RiskScore }).HasDatabaseName("ix_crm_customer_scores_tenant_risk");
        builder.HasIndex(x => new { x.TenantId, x.RepurchaseScore }).HasDatabaseName("ix_crm_customer_scores_tenant_repurchase");
        builder.HasIndex(x => new { x.TenantId, x.LifetimeValue }).HasDatabaseName("ix_crm_customer_scores_tenant_ltv");
        builder.HasIndex(x => new { x.TenantId, x.LastCalculatedAt }).HasDatabaseName("ix_crm_customer_scores_tenant_calculated");

        // Relationship
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
