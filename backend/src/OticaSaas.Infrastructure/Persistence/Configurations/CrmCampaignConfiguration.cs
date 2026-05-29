using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CrmCampaignConfiguration : IEntityTypeConfiguration<CrmCampaign>
{
    public void Configure(EntityTypeBuilder<CrmCampaign> builder)
    {
        builder.ToTable("crm_campaigns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.SegmentId)
            .HasMaxLength(100);

        builder.Property(x => x.HasInsurance)
            .HasMaxLength(10);

        builder.Property(x => x.MessageTemplate)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.GeneratedRevenue)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.StartedAt);

        builder.Property(x => x.CompletedAt);

        // Indexes
        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_crm_campaigns_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.Type })
            .HasDatabaseName("ix_crm_campaigns_tenant_type");

        builder.HasIndex(x => new { x.TenantId, x.StartDate, x.EndDate })
            .HasDatabaseName("ix_crm_campaigns_tenant_dates");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_crm_campaigns_tenant_created_at");
    }
}
