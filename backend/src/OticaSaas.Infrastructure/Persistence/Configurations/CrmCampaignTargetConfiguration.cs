using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmCampaignTargetConfiguration : IEntityTypeConfiguration<CrmCampaignTarget>
{
    public void Configure(EntityTypeBuilder<CrmCampaignTarget> builder)
    {
        builder.ToTable("crm_campaign_targets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.CampaignId)
            .IsRequired();

        builder.Property(x => x.CustomerId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.SkipReason)
            .HasMaxLength(255);

        builder.Property(x => x.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.Message)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.ExternalMessageId)
            .HasMaxLength(255);

        builder.Property(x => x.EstimatedValue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.ActualRevenue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.ConvertedAt);

        builder.Property(x => x.ConversionSaleId);

        builder.Property(x => x.ConversionSource)
            .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.CampaignId })
            .HasDatabaseName("ix_crm_campaign_targets_tenant_campaign");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_crm_campaign_targets_tenant_customer");

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_campaign_targets_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.NextRetryAt })
            .HasDatabaseName("ix_crm_campaign_targets_tenant_retry");

        // Unique constraint to prevent duplicate targets per campaign
        builder.HasIndex(x => new { x.CampaignId, x.CustomerId })
            .IsUnique()
            .HasDatabaseName("ux_crm_campaign_targets_campaign_customer");

        // Relationships
        builder.HasOne(x => x.Campaign)
            .WithMany(x => x.Targets)
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
