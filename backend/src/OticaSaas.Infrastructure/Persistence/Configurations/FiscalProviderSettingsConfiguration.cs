using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalProviderSettingsConfiguration : IEntityTypeConfiguration<FiscalProviderSettings>
{
    public void Configure(EntityTypeBuilder<FiscalProviderSettings> builder)
    {
        builder.ToTable("fiscal_provider_settings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.ProviderType).IsRequired().HasMaxLength(32).HasDefaultValue("fake");
        builder.Property(x => x.Environment).IsRequired().HasMaxLength(32).HasDefaultValue("homologation");
        builder.Property(x => x.BaseUrl).HasMaxLength(512);
        builder.Property(x => x.ApiKey).HasMaxLength(512);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("active");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_provider_settings_tenant_branch")
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_fiscal_provider_settings_tenant_branch_status");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
