using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmAiInsightsConfiguration : IEntityTypeConfiguration<CrmAiInsights>
{
    public void Configure(EntityTypeBuilder<CrmAiInsights> builder)
    {
        builder.ToTable("crm_ai_insights");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId).IsRequired();

        // Insight content
        builder.Property(x => x.Category).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.Recommendation).HasMaxLength(1000);
        builder.Property(x => x.Data).HasColumnType("jsonb");

        // Metrics
        builder.Property(x => x.ImpactScore).HasPrecision(5, 2);
        builder.Property(x => x.AffectedCustomers);
        builder.Property(x => x.PotentialRevenue).HasPrecision(18, 2);

        // Status
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.Property(x => x.IsActionable).IsRequired();
        builder.Property(x => x.Priority).IsRequired();

        // Metadata
        builder.Property(x => x.GeneratedBy).HasMaxLength(50);
        builder.Property(x => x.GeneratedAt).IsRequired().HasDefaultValueSql("now()");
        builder.Property(x => x.ReviewedAt);
        builder.Property(x => x.ReviewedBy);
        builder.Property(x => x.DismissedAt);
        builder.Property(x => x.DismissedBy);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.Status, x.Priority }).HasDatabaseName("ix_crm_ai_insights_tenant_status_priority");
        builder.HasIndex(x => new { x.TenantId, x.Category }).HasDatabaseName("ix_crm_ai_insights_tenant_category");
        builder.HasIndex(x => new { x.TenantId, x.GeneratedAt }).HasDatabaseName("ix_crm_ai_insights_tenant_generated");
        builder.HasIndex(x => x.IsActionable).HasDatabaseName("ix_crm_ai_insights_actionable");
    }
}
