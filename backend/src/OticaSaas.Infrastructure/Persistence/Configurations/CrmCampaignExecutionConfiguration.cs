using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmCampaignExecutionConfiguration : IEntityTypeConfiguration<CrmCampaignExecution>
{
    public void Configure(EntityTypeBuilder<CrmCampaignExecution> builder)
    {
        builder.ToTable("crm_campaign_executions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.CampaignId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(1000);

        builder.Property(x => x.StartedAt)
            .IsRequired();

        builder.Property(x => x.SkippedTargets);

        builder.Property(x => x.TotalRevenueGenerated)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.ConvertedCount);

        builder.Property(x => x.ConversionRate)
            .HasColumnType("decimal(5,4)");

        builder.Property(x => x.CompletedAt);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CampaignId })
            .HasDatabaseName("ix_crm_campaign_executions_tenant_campaign");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_campaign_executions_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.StartedAt })
            .HasDatabaseName("ix_crm_campaign_executions_tenant_started_at");

        // Relationships
        builder.HasOne(x => x.Campaign)
            .WithMany(x => x.Executions)
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
