using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class TenantFeaturesConfiguration : IEntityTypeConfiguration<TenantFeatures>
{
    public void Configure(EntityTypeBuilder<TenantFeatures> builder)
    {
        builder.ToTable("tenant_features");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId).IsRequired();

        // Feature Flags
        builder.Property(x => x.CrmAiEnabled).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.CrmAutomationEnabled).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.CrmWhatsappEnabled).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.CrmAgentEnabled).IsRequired().HasDefaultValue(false);

        // Silence Window
        builder.Property(x => x.AllowedStartTime).HasMaxLength(5); // HH:mm
        builder.Property(x => x.AllowedEndTime).HasMaxLength(5); // HH:mm
        builder.Property(x => x.AllowSunday).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AllowHolidays).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AllowDeliveryWithDebt).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.FiscalEnabled).IsRequired().HasDefaultValue(false);

        // Timestamps
        builder.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);

        // Indexes
        builder.HasIndex(x => x.TenantId).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.CrmAutomationEnabled });
        builder.HasIndex(x => new { x.TenantId, x.CrmWhatsappEnabled });

        // Relationship
        builder.HasOne(x => x.Tenant)
            .WithOne()
            .HasForeignKey<TenantFeatures>(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
